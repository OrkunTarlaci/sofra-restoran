using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestoranSistemi.Data;
using RestoranSistemi.Models;
using RestoranSistemi.Servisler;
using RestoranSistemi.ViewModels;

namespace RestoranSistemi.Controllers;

// Garsonun ekranı: masalar, adisyonlar, servis, ödeme (POS) ve fiş.
[Authorize(Roles = Roller.Garson)]
public class SalonController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly BildirimServisi _bildirim;
    private readonly SiparisServisi _siparisServisi;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly KampanyaServisi _kampanyalar;
    private readonly MasaYonlendirici _yonlendirici;

    public SalonController(UygulamaDbContext db, BildirimServisi bildirim, SiparisServisi siparisServisi,
        UserManager<Kullanici> kullaniciYoneticisi, KampanyaServisi kampanyalar, MasaYonlendirici yonlendirici)
    {
        _db = db;
        _bildirim = bildirim;
        _siparisServisi = siparisServisi;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _kampanyalar = kampanyalar;
        _yonlendirici = yonlendirici;
    }

    // ---------- Masa planı ----------

    public async Task<IActionResult> Index() => View(await SalonAsync());

    public async Task<IActionResult> Plan() => PartialView("_Plan", await SalonAsync());

    private async Task<SalonViewModel> SalonAsync()
    {
        var masalar = await _db.Masalar.OrderBy(m => m.No).ToListAsync();
        var acikAdisyonlar = await _db.Adisyonlar
            .Include(a => a.Siparisler).ThenInclude(s => s.Kalemler)
            .Where(a => a.Durum == AdisyonDurumu.Acik)
            .ToListAsync();

        var bugun = DateTime.Today;
        var kapananSayisi = await _db.Adisyonlar
            .CountAsync(a => a.Durum == AdisyonDurumu.Kapandi && a.KapanisZamani >= bugun);
        // Ciro, bugün alınan bütün ödemelerdir; bölünmüş hesabın ilk ödemeleri de kasaya girmiş sayılır.
        var bugunkuOdemeler = await _db.Odemeler.Where(o => o.Zaman >= bugun).Select(o => o.Tutar).ToListAsync();

        var model = new SalonViewModel
        {
            Masalar = masalar.Select(m => new MasaDurumu { Masa = m, Adisyon = acikAdisyonlar.FirstOrDefault(a => a.MasaId == m.Id) }).ToList(),
            BugunkuCiro = bugunkuOdemeler.Sum(),
            BugunKapananAdisyon = kapananSayisi
        };

        model.ServiseHazir = acikAdisyonlar
            .SelectMany(a => a.Siparisler.Where(s => s.Durum == SiparisDurumu.Hazir).Select(s => { s.Adisyon = a; a.Masa = masalar.First(m => m.Id == a.MasaId); return s; }))
            .OrderBy(s => s.HazirZamani)
            .ToList();

        return model;
    }

    // ---------- Masa adisyonu ----------

    public async Task<IActionResult> Masa(int id)
    {
        var model = await DetayAsync(id);
        return model == null ? NotFound() : View(model);
    }

    public async Task<IActionResult> MasaDetay(int id)
    {
        var model = await DetayAsync(id);
        return model == null ? NotFound() : PartialView("_Adisyon", model);
    }

    private async Task<AdisyonDetayViewModel?> DetayAsync(int masaId)
    {
        var masa = await _db.Masalar.FindAsync(masaId);
        if (masa == null) return null;

        var adisyon = await _db.Adisyonlar
            .Include(a => a.Siparisler).ThenInclude(s => s.Kalemler)
            .Include(a => a.Odemeler)
            .FirstOrDefaultAsync(a => a.MasaId == masaId && a.Durum == AdisyonDurumu.Acik);

        var menu = await _db.Kategoriler
            .Include(k => k.Urunler.Where(u => u.Aktif).OrderBy(u => u.Ad))
            .ThenInclude(u => u.Secenekler.OrderBy(x => x.Sira))
            .OrderBy(k => k.Sira)
            .ToListAsync();

        // Taşıma listesi için diğer masaların doluluğu.
        var acikMasaIdleri = await _db.Adisyonlar.Where(a => a.Durum == AdisyonDurumu.Acik).Select(a => a.MasaId).ToListAsync();
        var digerleri = await _db.Masalar.Where(m => m.Id != masaId).OrderBy(m => m.No).ToListAsync();

        return new AdisyonDetayViewModel
        {
            Masa = masa,
            Adisyon = adisyon,
            Menu = menu,
            Fiyatlar = await _kampanyalar.TabloAsync(),
            DigerMasalar = digerleri.Select(m => (m, m.OturmaZamani != null || acikMasaIdleri.Contains(m.Id))).ToList()
        };
    }

    // Garson masaya kendisi ürün ekler; sipariş yine mutfağa düşer.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UrunEkle(int masaId, string? secim, int adet = 1, string? not = null, List<int>? secenekler = null)
    {
        var masa = await _db.Masalar.FindAsync(masaId);
        if (masa == null) return NotFound();

        // Seçim "u7" (ürün) ya da "p1" (menü paketi) biçiminde gelir.
        var kalem = new SepetKalemi { Adet = adet, Not = not, Secenekler = secenekler ?? new() };
        if (secim?.Length > 1 && int.TryParse(secim[1..], out var secimId))
        {
            if (secim[0] == 'p') kalem.KampanyaId = secimId; else kalem.UrunId = secimId;
        }

        var (_, hata) = await _siparisServisi.OlusturAsync(masa, new[] { kalem }, null, SiparisKaynagi.Garson, null);
        TempData[hata == null ? "Mesaj" : "Hata"] = hata ?? "Sipariş mutfağa gönderildi.";
        return RedirectToAction(nameof(Masa), new { id = masaId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ServisEt(int id, int? masaId = null)
    {
        var siparis = await _db.Siparisler.Include(s => s.Adisyon).ThenInclude(a => a!.Masa).FirstOrDefaultAsync(s => s.Id == id);
        if (siparis == null) return NotFound();

        if (siparis.Durum == SiparisDurumu.Hazir)
        {
            siparis.Durum = SiparisDurumu.ServisEdildi;
            await _db.SaveChangesAsync();
            await _bildirim.DuyurAsync(siparis.Adisyon!.Masa!.Kod, "servis");
        }
        return masaId.HasValue ? RedirectToAction(nameof(Masa), new { id = masaId }) : RedirectToAction(nameof(Index));
    }

    // Adisyondan tek kalem düşürme (yanlış girilen ya da müşterinin vazgeçtiği ürün).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KalemSil(int id)
    {
        var kalem = await _db.SiparisKalemleri
            .Include(k => k.Siparis).ThenInclude(s => s!.Kalemler)
            .Include(k => k.Siparis).ThenInclude(s => s!.Adisyon).ThenInclude(a => a!.Masa)
            .FirstOrDefaultAsync(k => k.Id == id);
        if (kalem == null) return NotFound();

        var siparis = kalem.Siparis!;
        var masa = siparis.Adisyon!.Masa!;
        if (siparis.Adisyon.Durum != AdisyonDurumu.Acik)
        {
            TempData["Hata"] = "Kapanmış adisyon değiştirilemez.";
            return RedirectToAction(nameof(Masa), new { id = masa.Id });
        }

        if (kalem.OdenenAdet > 0)
        {
            TempData["Hata"] = $"{kalem.UrunAdi} için ödeme alındı, adisyondan çıkarılamaz.";
            return RedirectToAction(nameof(Masa), new { id = masa.Id });
        }
        var odenen = await _db.Odemeler.Where(o => o.AdisyonId == siparis.AdisyonId).Select(o => o.Tutar).ToListAsync();
        var kalemTutarlari = await _db.SiparisKalemleri
            .Where(k => k.Siparis!.AdisyonId == siparis.AdisyonId && k.Siparis.Durum != SiparisDurumu.Iptal)
            .Select(k => new { k.BirimFiyat, k.Adet }).ToListAsync();
        if (kalemTutarlari.Sum(k => k.BirimFiyat * k.Adet) - kalem.Tutar < odenen.Sum())
        {
            TempData["Hata"] = "Bu hesaptan alınan ödeme, ürün çıkarılınca kalan tutarı aşıyor. Ürün çıkarılamaz.";
            return RedirectToAction(nameof(Masa), new { id = masa.Id });
        }

        // Siparişin son kalemi silinirse sipariş iptal sayılır.
        if (siparis.Kalemler.Count == 1)
            siparis.Durum = SiparisDurumu.Iptal;
        else
            _db.SiparisKalemleri.Remove(kalem);

        await _db.SaveChangesAsync();
        await _bildirim.DuyurAsync(masa.Kod, "kalem-silindi");
        TempData["Mesaj"] = $"{kalem.UrunAdi} adisyondan çıkarıldı.";
        return RedirectToAction(nameof(Masa), new { id = masa.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CagriKapat(int id, bool masayaGit = false)
    {
        var masa = await _db.Masalar.FindAsync(id);
        if (masa == null) return NotFound();

        masa.CagriTuru = null;
        masa.CagriZamani = null;
        await _db.SaveChangesAsync();
        await _bildirim.DuyurAsync(masa.Kod, "cagri-kapandi", masa.No);
        return masayaGit ? RedirectToAction(nameof(Masa), new { id }) : RedirectToAction(nameof(Index));
    }

    // Misafir oturdu ama sipariş vermeden kalktıysa masayı boşa çıkarır.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MasayiBosalt(int id)
    {
        var masa = await _db.Masalar.FindAsync(id);
        if (masa == null) return NotFound();

        var adisyon = await _db.Adisyonlar.Include(a => a.Siparisler).ThenInclude(s => s.Kalemler)
            .FirstOrDefaultAsync(a => a.MasaId == id && a.Durum == AdisyonDurumu.Acik);
        if (adisyon != null && adisyon.Siparisler.Any(s => s.Durum != SiparisDurumu.Iptal))
        {
            TempData["Hata"] = "Masada hesabı açık sipariş var. Önce ödemeyi alın.";
            return RedirectToAction(nameof(Masa), new { id });
        }

        if (adisyon != null) OdemesizKapat(adisyon);
        masa.OturmaZamani = null;
        masa.KisiSayisi = null;
        masa.CagriTuru = null;
        masa.CagriZamani = null;
        await _db.SaveChangesAsync();
        await _bildirim.DuyurAsync(masa.Kod, "masa-bosaldi", masa.No);
        TempData["Mesaj"] = $"Masa {masa.No} boşaltıldı.";
        return RedirectToAction(nameof(Index));
    }

    // Sipariş vermeden oturmuş bütün masaları tek seferde boşaltır.
    // Demo ya da gün sonu için: QR okutulup sipariş verilmeyen masalar dolu görünmesin.
    // Hesabında sipariş olan masalara dokunulmaz, onların ödemesi alınmalıdır.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SiparissizleriBosalt()
    {
        var masalar = await _db.Masalar.Where(m => m.OturmaZamani != null).ToListAsync();
        var bosaltilan = new List<Masa>();

        foreach (var masa in masalar)
        {
            var adisyon = await _db.Adisyonlar.Include(a => a.Siparisler)
                .FirstOrDefaultAsync(a => a.MasaId == masa.Id && a.Durum == AdisyonDurumu.Acik);
            if (adisyon != null && adisyon.Siparisler.Any(s => s.Durum != SiparisDurumu.Iptal)) continue;

            if (adisyon != null) OdemesizKapat(adisyon);
            masa.OturmaZamani = null;
            masa.KisiSayisi = null;
            masa.CagriTuru = null;
            masa.CagriZamani = null;
            bosaltilan.Add(masa);
        }

        await _db.SaveChangesAsync();
        foreach (var masa in bosaltilan) await _bildirim.DuyurAsync(masa.Kod, "masa-bosaldi", masa.No);

        TempData["Mesaj"] = bosaltilan.Count == 0
            ? "Boşaltılacak masa yok: sipariş vermeden oturan misafir bulunmuyor."
            : $"{bosaltilan.Count} masa boşaltıldı (Masa {string.Join(", ", bosaltilan.Select(m => m.No).OrderBy(n => n))}).";
        return RedirectToAction(nameof(Index));
    }

    // Ödenecek bir şeyi kalmamış adisyon. Hiç siparişi yoksa silinir. Yalnızca iptal edilmiş
    // siparişleri varsa silinmez, "Iptal" durumuyla kapanır: iptal kayıtları gün sonu ve Z raporunda kalır.
    private void OdemesizKapat(Adisyon adisyon)
    {
        if (adisyon.Siparisler.Count == 0)
        {
            _db.Adisyonlar.Remove(adisyon);
            return;
        }
        adisyon.Durum = AdisyonDurumu.Iptal;
        adisyon.KapanisZamani = DateTime.Now;
        adisyon.OdenenToplam = 0;
    }

    // ---------- Masa taşıma ve birleştirme ----------

    // Misafirleri başka masaya alır. Hedef masa boşsa hesap olduğu gibi taşınır;
    // hedefte de misafir varsa iki masanın hesabı tek adisyonda birleşir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tasi(int id, int hedefId)
    {
        var kaynak = await _db.Masalar.FindAsync(id);
        var hedef = await _db.Masalar.FindAsync(hedefId);
        if (kaynak == null || hedef == null)
        {
            TempData["Hata"] = "Taşınacak masayı seçin.";
            return RedirectToAction(nameof(Masa), new { id });
        }
        if (kaynak.Id == hedef.Id)
        {
            TempData["Hata"] = "Aynı masaya taşınamaz, başka bir masa seçin.";
            return RedirectToAction(nameof(Masa), new { id });
        }

        var kaynakAdisyon = await _db.Adisyonlar.FirstOrDefaultAsync(a => a.MasaId == kaynak.Id && a.Durum == AdisyonDurumu.Acik);
        var hedefAdisyon = await _db.Adisyonlar.FirstOrDefaultAsync(a => a.MasaId == hedef.Id && a.Durum == AdisyonDurumu.Acik);
        if (kaynakAdisyon == null && kaynak.OturmaZamani == null)
        {
            TempData["Hata"] = $"Masa {kaynak.No} boş, taşınacak misafir yok.";
            return RedirectToAction(nameof(Masa), new { id });
        }

        var eskiOturma = kaynak.OturmaZamani.HasValue ? MasaYonlendirici.Kimlik(kaynak.Kod, kaynak.OturmaZamani.Value) : null;
        var birlesti = hedefAdisyon != null || hedef.OturmaZamani != null;

        await using (var islem = await _db.Database.BeginTransactionAsync())
        {
            if (!birlesti)
            {
                // Boş masaya taşıma: adisyon, oturma anı ve bekleyen çağrı yeni masaya geçer.
                if (kaynakAdisyon != null) kaynakAdisyon.MasaId = hedef.Id;
                hedef.OturmaZamani = kaynak.OturmaZamani ?? DateTime.Now;
                hedef.KisiSayisi = kaynak.KisiSayisi;
                hedef.CagriTuru = kaynak.CagriTuru;
                hedef.CagriZamani = kaynak.CagriZamani;
            }
            else
            {
                hedef.OturmaZamani ??= kaynak.OturmaZamani ?? DateTime.Now;
                if (hedef.CagriTuru == null)
                {
                    hedef.CagriTuru = kaynak.CagriTuru;
                    hedef.CagriZamani = kaynak.CagriZamani;
                }

                if (kaynakAdisyon != null)
                {
                    if (hedefAdisyon == null)
                    {
                        hedefAdisyon = new Adisyon { MasaId = hedef.Id, AcilisZamani = kaynakAdisyon.AcilisZamani };
                        _db.Adisyonlar.Add(hedefAdisyon);
                        await _db.SaveChangesAsync();
                    }

                    // Siparişler ve alınmış ödemeler hedef adisyona geçer, kaynak adisyon silinir.
                    var hedefAdisyonId = hedefAdisyon.Id;
                    await _db.Siparisler.Where(s => s.AdisyonId == kaynakAdisyon.Id)
                        .ExecuteUpdateAsync(x => x.SetProperty(s => s.AdisyonId, hedefAdisyonId));
                    await _db.Odemeler.Where(o => o.AdisyonId == kaynakAdisyon.Id)
                        .ExecuteUpdateAsync(x => x.SetProperty(o => o.AdisyonId, hedefAdisyonId));

                    if (kaynakAdisyon.AcilisZamani < hedefAdisyon.AcilisZamani) hedefAdisyon.AcilisZamani = kaynakAdisyon.AcilisZamani;
                    // Eşit bölüşüm iki masanın toplamına göre yeniden yapılmalı.
                    hedefAdisyon.EsitBolumKisi = null;
                    hedefAdisyon.EsitBolumOdenen = 0;
                    _db.Adisyonlar.Remove(kaynakAdisyon);
                }
            }

            kaynak.OturmaZamani = null;
            kaynak.KisiSayisi = null;
            kaynak.CagriTuru = null;
            kaynak.CagriZamani = null;

            await _db.SaveChangesAsync();
            await islem.CommitAsync();
        }

        // Müşterinin telefonu eski masanın sayfasındaysa yeni masaya geçer.
        if (eskiOturma != null)
            _yonlendirici.Ekle(eskiOturma, MasaYonlendirici.Kimlik(hedef.Kod, hedef.OturmaZamani!.Value));
        await _bildirim.DuyurAsync(kaynak.Kod, "masa-tasindi", kaynak.No);
        await _bildirim.DuyurAsync(hedef.Kod, "masa-birlesti", hedef.No);

        TempData["Mesaj"] = birlesti
            ? $"Masalar birleştirildi: Masa {kaynak.No} → Masa {hedef.No}. Hesap tek adisyonda."
            : $"Misafirler taşındı: Masa {kaynak.No} → Masa {hedef.No}.";
        return RedirectToAction(nameof(Masa), new { id = hedef.Id });
    }

    // ---------- Ödeme (POS), hesap bölme ve fiş ----------

    public async Task<IActionResult> Odeme(int id)
    {
        var adisyon = await AdisyonGetirAsync(id);
        if (adisyon == null) return NotFound();
        if (adisyon.Durum == AdisyonDurumu.Kapandi) return RedirectToAction(nameof(Fis), new { id });

        return View(adisyon);
    }

    // Tek ödeme alır. mod:
    //  "tamami" : kalan tutarın hepsi,
    //  "urun"   : seçilen ürünler (her kişi kendi yediğini öder),
    //  "esit"   : kalan tutar kişi sayısına eşit bölünür, her seferinde bir pay alınır.
    // Kalan sıfırlanınca adisyon kapanır ve fiş çıkar; değilse ara fiş için ödeme sayfasına dönülür.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OdemeAl(int id, string? mod, OdemeYontemi yontem, decimal? alinan, int? kisi, Dictionary<int, int>? kalem)
    {
        var adisyon = await AdisyonGetirAsync(id);
        if (adisyon == null) return NotFound();
        if (adisyon.Durum == AdisyonDurumu.Kapandi) return RedirectToAction(nameof(Fis), new { id });

        var kalan = adisyon.Kalan;
        if (kalan <= 0)
        {
            TempData["Hata"] = "Adisyonda ödenecek tutar yok.";
            return RedirectToAction(nameof(Masa), new { id = adisyon.MasaId });
        }

        var gecerliKalemler = adisyon.Siparisler.Where(s => s.Durum != SiparisDurumu.Iptal).SelectMany(s => s.Kalemler).ToList();
        var odeme = new Odeme { Yontem = yontem };
        decimal tutar;

        switch (mod)
        {
            case "urun":
            {
                if (adisyon.EsitBolumKisi != null)
                    return Hata("Hesap eşit bölünmeye başlandı. Kalan payları alın ya da kalanın tamamını tahsil edin.");

                foreach (var (kalemId, adet) in (kalem ?? new()).Where(x => x.Value > 0))
                {
                    var k = gecerliKalemler.FirstOrDefault(x => x.Id == kalemId);
                    if (k == null) return Hata("Seçilen bir ürün bu hesapta yok. Sayfayı yenileyin.");
                    if (adet > k.Adet - k.OdenenAdet) return Hata($"{k.UrunAdi} için ödenmemiş adetten fazlası seçildi.");

                    k.OdenenAdet += adet;
                    var ad = k.Secenekler == null ? k.UrunAdi : $"{k.UrunAdi} ({k.Secenekler})";
                    odeme.Kalemler.Add(new OdemeKalemi
                    {
                        SiparisKalemiId = k.Id,
                        UrunAdi = ad.Length > 200 ? ad[..200] : ad,
                        Adet = adet,
                        Tutar = k.BirimFiyat * adet
                    });
                }
                if (odeme.Kalemler.Count == 0) return Hata("Ödenecek ürünleri seçin.");
                tutar = Math.Min(odeme.Kalemler.Sum(x => x.Tutar), kalan);
                odeme.Aciklama = "Ürün bazında";
                break;
            }
            case "esit":
            {
                var n = adisyon.EsitBolumKisi ?? kisi ?? 0;
                if (n < 2 || n > 20) return Hata("Kişi sayısı 2 ile 20 arasında olmalı.");
                if (adisyon.EsitBolumKisi == null)
                {
                    adisyon.EsitBolumKisi = n;
                    adisyon.EsitBolumOdenen = 0;
                }
                // Kalan tutar kalan kişilere bölünür; kuruş farkı son kişiye kalır, toplam hep tutar.
                var kalanPay = n - adisyon.EsitBolumOdenen;
                tutar = kalanPay <= 1 ? kalan : Math.Round(kalan / kalanPay, 2, MidpointRounding.AwayFromZero);
                adisyon.EsitBolumOdenen++;
                odeme.Aciklama = $"Eşit pay {Math.Min(adisyon.EsitBolumOdenen, n)}/{n}";
                break;
            }
            default:
                tutar = kalan;
                odeme.Aciklama = adisyon.Odemeler.Any() ? "Kalan tutar" : "Hesabın tamamı";
                break;
        }

        var sonOdeme = tutar >= kalan;
        if (sonOdeme && adisyon.Siparisler.Any(s => s.Durum is SiparisDurumu.Yeni or SiparisDurumu.Hazirlaniyor))
            return Hata("Mutfakta hazırlanan sipariş var. Hazır olunca ya da iptal edilince hesabı kapatabilirsiniz. Bu arada ürün bazında ya da eşit pay alabilirsiniz.");
        if (yontem == OdemeYontemi.Nakit && (alinan ?? 0) < tutar)
            return Hata($"Alınan nakit, ödenecek tutardan ({Bicim.Para(tutar)}) az olamaz.");

        var garson = await _kullaniciYoneticisi.GetUserAsync(User);
        odeme.Tutar = tutar;
        odeme.Alinan = yontem == OdemeYontemi.Nakit ? alinan : null;
        odeme.Personel = garson?.AdSoyad;
        adisyon.Odemeler.Add(odeme);

        if (!sonOdeme)
        {
            await _db.SaveChangesAsync();
            await _bildirim.DuyurAsync(adisyon.Masa!.Kod, "odeme", adisyon.Masa.No);
            TempData["Mesaj"] = $"{Bicim.Para(tutar)} alındı ({(yontem == OdemeYontemi.Kart ? "kart" : "nakit")}). Kalan {Bicim.Para(adisyon.Kalan)}.";
            TempData["AraFis"] = odeme.Id;
            return RedirectToAction(nameof(Odeme), new { id });
        }

        // Son ödeme: bütün ürünler ödenmiş sayılır, hazır olup masaya gitmemiş siparişler de servis edilmiş sayılır.
        foreach (var k in gecerliKalemler) k.OdenenAdet = k.Adet;
        foreach (var s in adisyon.Siparisler.Where(s => s.Durum == SiparisDurumu.Hazir))
            s.Durum = SiparisDurumu.ServisEdildi;

        adisyon.Durum = AdisyonDurumu.Kapandi;
        adisyon.KapanisZamani = DateTime.Now;
        adisyon.OdenenToplam = adisyon.Odenen;
        // Tek yöntemle ödendiyse o yöntem; bölünmüş hesapta en büyük tutarın yöntemi yazılır.
        adisyon.OdemeYontemi = adisyon.Odemeler.GroupBy(o => o.Yontem).OrderByDescending(g => g.Sum(o => o.Tutar)).First().Key;
        adisyon.AlinanTutar = odeme.Alinan ?? odeme.Tutar;
        adisyon.KapatanPersonel = garson?.AdSoyad;

        // Masa boşaldı: çağrı ve oturma bilgisi temizlenir, masa QR'ı okutulunca yeniden dolabilir.
        adisyon.Masa!.CagriTuru = null;
        adisyon.Masa.CagriZamani = null;
        adisyon.Masa.OturmaZamani = null;
        adisyon.Masa.KisiSayisi = null;

        await _db.SaveChangesAsync();
        await _bildirim.DuyurAsync(adisyon.Masa.Kod, "hesap-kapandi", adisyon.Masa.No);

        return RedirectToAction(nameof(Fis), new { id, yazdir = true });

        IActionResult Hata(string mesaj)
        {
            TempData["Hata"] = mesaj;
            return RedirectToAction(nameof(Odeme), new { id });
        }
    }

    // Bölünmüş hesapta tek ödemenin fişi (o kişiye verilen ara fiş).
    public async Task<IActionResult> AraFis(int id, bool yazdir = false)
    {
        var odeme = await _db.Odemeler
            .Include(o => o.Kalemler)
            .Include(o => o.Adisyon).ThenInclude(a => a!.Masa)
            .Include(o => o.Adisyon).ThenInclude(a => a!.Odemeler)
            .Include(o => o.Adisyon).ThenInclude(a => a!.Siparisler).ThenInclude(s => s.Kalemler)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (odeme == null) return NotFound();
        ViewData["Yazdir"] = yazdir;
        return View(odeme);
    }

    public async Task<IActionResult> Fis(int id, bool yazdir = false)
    {
        var adisyon = await AdisyonGetirAsync(id);
        if (adisyon == null) return NotFound();
        ViewData["Yazdir"] = yazdir;
        return View(adisyon);
    }

    // Kapanan hesaplar ve günlük kasa özeti.
    public async Task<IActionResult> Gecmis(DateTime? gun)
    {
        var secilen = (gun ?? DateTime.Today).Date;
        var adisyonlar = await _db.Adisyonlar
            .Include(a => a.Masa)
            .Include(a => a.Siparisler).ThenInclude(s => s.Kalemler)
            .Include(a => a.Odemeler)
            .Where(a => a.Durum == AdisyonDurumu.Kapandi && a.KapanisZamani >= secilen && a.KapanisZamani < secilen.AddDays(1))
            .OrderByDescending(a => a.KapanisZamani)
            .ToListAsync();

        return View(new GecmisViewModel { Gun = secilen, Adisyonlar = adisyonlar });
    }

    private Task<Adisyon?> AdisyonGetirAsync(int id) =>
        _db.Adisyonlar
            .Include(a => a.Masa)
            .Include(a => a.Siparisler).ThenInclude(s => s.Kalemler)
            .Include(a => a.Odemeler).ThenInclude(o => o.Kalemler)
            .FirstOrDefaultAsync(a => a.Id == id);
}
