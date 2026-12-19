using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestoranSistemi.Data;
using RestoranSistemi.Models;
using RestoranSistemi.Servisler;
using RestoranSistemi.ViewModels;

namespace RestoranSistemi.Controllers;

// Her masanın kendi sabit QR'ı vardır ve /m/{kod} adresini açar.
// Boş masanın QR'ını okutan telefon o masaya oturmuş sayılır; aynı masadaki arkadaşları da
// aynı QR'ı okutup aynı hesaba sipariş verir. Giriş zorunlu değil; giriş yapan müşterinin
// siparişleri hesabına da kaydedilir.
public class MasaController : Controller
{
    // Telefonun hangi masaya, hangi oturuşta bağlandığı: "{kod}.{OturmaZamani.Ticks}".
    // Hesap kapanıp masaya başkası oturunca oturma anı değişir, eski telefon eski oturuşa dönemez.
    public const string MasaCerezi = "sofra-masa";

    private readonly UygulamaDbContext _db;
    private readonly SiparisServisi _siparisServisi;
    private readonly BildirimServisi _bildirim;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly KampanyaServisi _kampanyalar;
    private readonly MasaYonlendirici _yonlendirici;
    private readonly QrServisi _qr;

    public MasaController(UygulamaDbContext db, SiparisServisi siparisServisi, BildirimServisi bildirim,
        UserManager<Kullanici> kullaniciYoneticisi, KampanyaServisi kampanyalar, MasaYonlendirici yonlendirici,
        QrServisi qr)
    {
        _qr = qr;
        _db = db;
        _siparisServisi = siparisServisi;
        _bildirim = bildirim;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _kampanyalar = kampanyalar;
        _yonlendirici = yonlendirici;
    }

    public async Task<IActionResult> Index(string kod)
    {
        var masa = await _db.Masalar.FirstOrDefaultAsync(m => m.Kod == kod);
        if (masa == null) return View("Bulunamadi");

        // Garson bu müşterinin masasını taşıdıysa telefonu yeni masaya gönder.
        var oturma = Request.Cookies[MasaCerezi];
        if (oturma != null && oturma.StartsWith(kod + "."))
        {
            var yeni = _yonlendirici.Bul(oturma);
            if (yeni != null)
            {
                CereziYaz(yeni);
                TempData["Hosgeldin"] = "Garsonunuz sizi bu masaya aldı. Siparişleriniz ve hesabınız burada.";
                return Redirect("/m/" + yeni.Split('.')[0]);
            }
        }

        await OturtAsync(masa, oturma);

        var kategoriler = await _db.Kategoriler
            .Include(k => k.Urunler.Where(u => u.Aktif).OrderBy(u => u.Ad))
            .ThenInclude(u => u.Secenekler.OrderBy(s => s.Sira))
            .OrderBy(k => k.Sira)
            .ToListAsync();

        return View(new MasaMenuViewModel
        {
            Masa = masa,
            Kategoriler = kategoriler.Where(k => k.Urunler.Any()).ToList(),
            Fiyatlar = await _kampanyalar.TabloAsync()
        });
    }

    // QR okutulunca masayı dolu say ve telefonu bu oturuşa bağla.
    private async Task OturtAsync(Masa masa, string? cerez)
    {
        // Garson ya da şef menüyü kendi ekranından açtıysa masa dolmaz.
        if (User.IsInRole(Roller.Garson) || User.IsInRole(Roller.Sef)) return;

        if (masa.OturmaZamani == null)
        {
            // Bu telefon aynı masada daha önce oturup hesabı kapattıysa (eski sekmeyi yeniledi)
            // masayı yeniden doldurmayız; sipariş verirse zaten oturmuş sayılır.
            if (cerez != null && cerez.StartsWith(masa.Kod + ".")) return;
            if (await _db.Adisyonlar.AnyAsync(a => a.MasaId == masa.Id && a.Durum == AdisyonDurumu.Acik)) return;

            masa.OturmaZamani = DateTime.Now;
            masa.KisiSayisi = null;
            await _db.SaveChangesAsync();
            await _bildirim.DuyurAsync(masa.Kod, "misafir", masa.No);
            TempData["Hosgeldin"] = $"Hoş geldiniz! Masa {masa.No}. Menüden seçip siparişinizi verebilirsiniz.";
        }

        // Masaya yeni oturan da, aynı masaya sonradan katılan arkadaşı da bu oturuşun çerezini alır.
        var kimlik = MasaYonlendirici.Kimlik(masa.Kod, masa.OturmaZamani.Value);
        if (cerez != kimlik) CereziYaz(kimlik);
    }

    // Masanın QR resmi. Kod değişmedikçe resim de değişmez; tarayıcı bir saat önbellekte tutar.
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Client)]
    public async Task<IActionResult> Qr(string id)
    {
        var masa = await _db.Masalar.FirstOrDefaultAsync(m => m.Kod == id);
        if (masa == null) return NotFound();
        return File(_qr.Png($"{_qr.TabanAdres(Request)}/m/{masa.Kod}"), "image/png");
    }

    private void CereziYaz(string oturma) =>
        Response.Cookies.Append(MasaCerezi, oturma, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.Now.AddHours(8)
        });

    // Sepet onaylanınca telefondan JSON olarak gelir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SiparisVer([FromBody] SiparisIstegi istek)
    {
        if (istek == null) return BadRequest(new { hata = "Sipariş okunamadı. Sayfayı yenileyip tekrar deneyin." });
        var masa = await _db.Masalar.FirstOrDefaultAsync(m => m.Kod == istek.Kod);
        if (masa == null) return NotFound(new { hata = "Masa bulunamadı. QR kodu tekrar okutun." });

        var musteriId = User.IsInRole(Roller.Musteri) ? _kullaniciYoneticisi.GetUserId(User) : null;
        var (siparis, hata) = await _siparisServisi.OlusturAsync(masa, istek.Kalemler, istek.Not, SiparisKaynagi.Qr, musteriId);

        if (hata != null) return BadRequest(new { hata });

        // Masanın QR'ını doğrudan okutan müşteri de oturma çerezi alır; garson masayı taşırsa
        // telefonu yeni masaya yönlendirilebilsin.
        if (masa.OturmaZamani.HasValue)
        {
            var kimlik = MasaYonlendirici.Kimlik(masa.Kod, masa.OturmaZamani.Value);
            if (Request.Cookies[MasaCerezi] != kimlik) CereziYaz(kimlik);
        }
        return Ok(new { siparisNo = siparis!.Id, toplam = siparis.Toplam });
    }

    // Masanın açık hesabındaki siparişlerin anlık durumu (sayfa içinde yenilenen bölüm).
    public async Task<IActionResult> Durum(string kod)
    {
        var masa = await _db.Masalar.FirstOrDefaultAsync(m => m.Kod == kod);
        if (masa == null) return NotFound();

        var adisyon = await _db.Adisyonlar
            .Include(a => a.Siparisler).ThenInclude(s => s.Kalemler)
            .Include(a => a.Odemeler)
            .FirstOrDefaultAsync(a => a.MasaId == masa.Id && a.Durum == AdisyonDurumu.Acik);

        ViewData["Masa"] = masa;
        return PartialView("_Durum", adisyon);
    }

    // "Garson çağır" ve "Hesabı iste" düğmeleri.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cagir(string kod, string tur)
    {
        var masa = await _db.Masalar.FirstOrDefaultAsync(m => m.Kod == kod);
        if (masa == null) return NotFound();

        masa.CagriTuru = tur == "Hesap" ? "Hesap" : "Garson";
        masa.CagriZamani = DateTime.Now;
        await _db.SaveChangesAsync();
        await _bildirim.DuyurAsync(masa.Kod, masa.CagriTuru == "Hesap" ? "hesap-istendi" : "cagri", masa.No);

        return Ok(new { mesaj = masa.CagriTuru == "Hesap" ? "Hesabınız hazırlanıyor, garsonumuz geliyor." : "Garsonumuz birazdan masanızda." });
    }
}
