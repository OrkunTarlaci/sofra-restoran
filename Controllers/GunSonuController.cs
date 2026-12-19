using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestoranSistemi.Data;
using RestoranSistemi.Models;
using RestoranSistemi.Servisler;

namespace RestoranSistemi.Controllers;

// Gün sonu: garson kasayı kapatır ve Z raporunu yazdırır.
// X raporu günü kapatmadan o ana kadarki durumu gösterir; istenildiği kadar alınabilir.
[Authorize(Roles = Roller.Garson)]
public class GunSonuController : Controller
{
    // İki garson aynı anda "Gün sonu" derse iki Z raporu çıkmasın.
    private static readonly SemaphoreSlim Kilit = new(1, 1);

    private readonly UygulamaDbContext _db;
    private readonly GunSonuServisi _servis;
    private readonly UserManager<Kullanici> _kullanicilar;

    public GunSonuController(UygulamaDbContext db, GunSonuServisi servis, UserManager<Kullanici> kullanicilar)
    {
        _db = db;
        _servis = servis;
        _kullanicilar = kullanicilar;
    }

    public async Task<IActionResult> Index()
    {
        var baslangic = await _servis.DonemBaslangiciAsync();
        ViewBag.Gecmis = await _db.GunSonlari.OrderByDescending(g => g.Id).Take(30).ToListAsync();
        ViewBag.SiradakiNo = (await _db.GunSonlari.MaxAsync(g => (int?)g.Id) ?? 0) + 1;
        return View(await _servis.HesaplaAsync(baslangic, DateTime.Now, acikHesaplar: true));
    }

    // Ara rapor: günü kapatmaz, hiçbir şey kaydetmez.
    public async Task<IActionResult> XRaporu(bool yazdir = false)
    {
        var rapor = await _servis.HesaplaAsync(await _servis.DonemBaslangiciAsync(), DateTime.Now, personel: await AdAsync());
        ViewData["Yazdir"] = yazdir;
        return View("Rapor", rapor);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Al()
    {
        GunSonu z;
        await Kilit.WaitAsync();
        try
        {
            // Açık hesap varken gün kapanmaz: yarım kalan hesabın ödemeleri iki güne bölünmesin.
            var acikMasalar = await _db.Adisyonlar.Where(a => a.Durum == AdisyonDurumu.Acik)
                .Select(a => a.Masa!.No).OrderBy(n => n).ToListAsync();
            if (acikMasalar.Count > 0)
            {
                TempData["Hata"] = $"Açık hesap varken gün sonu alınamaz: Masa {string.Join(", ", acikMasalar)}. Önce bu hesapları kapatın.";
                return RedirectToAction(nameof(Index));
            }

            var bitis = DateTime.Now;
            var rapor = await _servis.HesaplaAsync(await _servis.DonemBaslangiciAsync(), bitis);
            z = new GunSonu
            {
                Baslangic = rapor.Baslangic,
                Bitis = bitis,
                Personel = await AdAsync(),
                HesapSayisi = rapor.HesapSayisi,
                OdemeSayisi = rapor.OdemeSayisi,
                NakitToplam = rapor.NakitToplam,
                KartToplam = rapor.KartToplam,
                IndirimToplam = rapor.IndirimToplam,
                IptalSayisi = rapor.IptalSayisi,
                IptalTutari = rapor.IptalTutari
            };
            _db.GunSonlari.Add(z);
            await _db.SaveChangesAsync();
        }
        finally
        {
            Kilit.Release();
        }

        TempData["Mesaj"] = $"Gün sonu alındı. Z-{z.Id:D4} kaydedildi, kasa sıfırdan başlıyor.";
        return RedirectToAction(nameof(Z), new { id = z.Id, yazdir = true });
    }

    // Kayıtlı Z raporu: her zaman aynı içeriği yeniden yazdırır.
    public async Task<IActionResult> Z(int id, bool yazdir = false)
    {
        var rapor = await _servis.ZRaporuAsync(id);
        if (rapor == null) return NotFound();
        ViewData["Yazdir"] = yazdir;
        return View("Rapor", rapor);
    }

    private async Task<string?> AdAsync() => (await _kullanicilar.GetUserAsync(User))?.AdSoyad;
}
