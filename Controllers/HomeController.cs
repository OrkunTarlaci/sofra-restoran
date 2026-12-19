using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestoranSistemi.Data;
using RestoranSistemi.Models;
using RestoranSistemi.ViewModels;

namespace RestoranSistemi.Controllers;

public class HomeController : Controller
{
    private readonly UygulamaDbContext _db;
    public HomeController(UygulamaDbContext db) => _db = db;

    // Personel giriş yaptıysa doğrudan kendi ekranına gider; diğer herkes tanıtım sayfasını görür.
    public async Task<IActionResult> Index()
    {
        if (User.IsInRole(Roller.Sef)) return RedirectToAction("Index", "Mutfak");
        if (User.IsInRole(Roller.Garson)) return RedirectToAction("Index", "Salon");

        return View(await MasaQrlariAsync());
    }

    // Ana sayfadaki masa QR'ları. Bir masa dolunca ya da boşalınca SignalR haber verir,
    // sayfa bu parçayı yeniden çeker ve "Boş / Dolu" yazıları güncellenir.
    public async Task<IActionResult> MasaQrlari()
    {
        ViewData["Sayac"] = true;
        return PartialView("_MasaQrlari", await MasaQrlariAsync());
    }

    // Eski dönen giriş QR'ının adresleri: artık her masanın kendi QR'ı var, ana sayfaya gönder.
    [Route("Karsilama/{**yol}")]
    public IActionResult EskiGiris() => RedirectToAction(nameof(Index));

    private async Task<List<MasaQrOgesi>> MasaQrlariAsync()
    {
        var acik = await _db.Adisyonlar.Where(a => a.Durum == AdisyonDurumu.Acik).Select(a => a.MasaId).ToListAsync();
        return (await _db.Masalar.OrderBy(m => m.No).ToListAsync())
            .Select(m => new MasaQrOgesi(m, m.OturmaZamani != null || acik.Contains(m.Id)))
            .ToList();
    }

    // Menü fotoğraflarının kaynak ve lisans bilgisi (Wikimedia Commons, CC lisansları atıf ister).
    public IActionResult Gorseller([FromServices] IWebHostEnvironment ortam)
    {
        var yol = Path.Combine(ortam.WebRootPath, "img", "menu", "kaynaklar.json");
        var liste = System.IO.File.Exists(yol)
            ? System.Text.Json.JsonSerializer.Deserialize<List<GorselKaynagi>>(System.IO.File.ReadAllText(yol), new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new()
            : new List<GorselKaynagi>();
        return View(liste);
    }

    public IActionResult Error() => View();
}
