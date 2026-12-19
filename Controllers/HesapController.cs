using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestoranSistemi.Data;
using RestoranSistemi.Models;
using RestoranSistemi.ViewModels;

namespace RestoranSistemi.Controllers;

// Kayıt, giriş, çıkış ve şifre değiştirme (EF Core Identity).
public class HesapController : Controller
{
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly SignInManager<Kullanici> _girisYoneticisi;
    private readonly UygulamaDbContext _db;

    public HesapController(UserManager<Kullanici> kullaniciYoneticisi, SignInManager<Kullanici> girisYoneticisi, UygulamaDbContext db)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _girisYoneticisi = girisYoneticisi;
        _db = db;
    }

    [HttpGet]
    public IActionResult Kayit(string? returnUrl = null)
    {
        ViewData["DonusUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid) return View(model);

        var kullanici = new Kullanici { UserName = model.Email, Email = model.Email, AdSoyad = model.AdSoyad };
        // CreateAsync şifreyi hash'leyip AspNetUsers tablosuna kaydeder.
        var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre);

        if (sonuc.Succeeded)
        {
            // Kayıt sayfasından gelen herkes müşteridir. Personel hesapları tohumlayıcıda oluşur.
            await _kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Musteri);
            await _girisYoneticisi.SignInAsync(kullanici, isPersistent: true);
            TempData["Mesaj"] = $"Hoş geldiniz, {kullanici.AdSoyad}.";
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }

        // Kullanıcı adı e-posta olduğu için "zaten var" hatası iki kez gelebilir; tekrarı atlıyoruz.
        foreach (var hata in sonuc.Errors.Select(h => h.Description).Distinct())
            ModelState.AddModelError(string.Empty, hata);
        return View(model);
    }

    [HttpGet]
    // returnUrl: giriş isteyen bir sayfadan gelindiyse, girişten sonra oraya dönülür.
    public IActionResult Giris(string? returnUrl = null) => View(new GirisViewModel { DonusUrl = returnUrl });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var sonuc = await _girisYoneticisi.PasswordSignInAsync(model.Email.Trim(), model.Sifre, model.BeniHatirla, lockoutOnFailure: false);
        if (sonuc.Succeeded)
        {
            if (!string.IsNullOrEmpty(model.DonusUrl) && Url.IsLocalUrl(model.DonusUrl))
                return Redirect(model.DonusUrl);
            // Ana sayfa, role göre doğru panele yönlendirir.
            return RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _girisYoneticisi.SignOutAsync();
        TempData["Mesaj"] = "Çıkış yaptınız.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [Authorize]
    public IActionResult SifreDegistir() => View();

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SifreDegistir(SifreDegistirViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
        if (kullanici == null) return RedirectToAction(nameof(Giris));

        // Mevcut şifre doğruysa yeni şifre kaydedilir.
        var sonuc = await _kullaniciYoneticisi.ChangePasswordAsync(kullanici, model.MevcutSifre, model.YeniSifre);
        if (sonuc.Succeeded)
        {
            await _girisYoneticisi.RefreshSignInAsync(kullanici);
            TempData["Mesaj"] = "Şifreniz değiştirildi.";
            return RedirectToAction("Index", "Home");
        }

        foreach (var hata in sonuc.Errors)
            ModelState.AddModelError(string.Empty, hata.Description);
        return View(model);
    }

    // Giriş yapmış müşterinin verdiği siparişler.
    [Authorize]
    public async Task<IActionResult> Siparislerim()
    {
        var id = _kullaniciYoneticisi.GetUserId(User);
        var siparisler = await _db.Siparisler
            .Include(s => s.Kalemler)
            .Include(s => s.Adisyon).ThenInclude(a => a!.Masa)
            .Where(s => s.MusteriId == id)
            .OrderByDescending(s => s.Zaman)
            .Take(50)
            .ToListAsync();
        return View(siparisler);
    }

    public IActionResult ErisimEngellendi() => View();
}
