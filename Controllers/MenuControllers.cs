using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RestoranSistemi.Data;
using RestoranSistemi.Models;

namespace RestoranSistemi.Controllers;

// Menüdeki ürünler: ekleme, listeleme, güncelleme, silme. Menüyü şefler yönetir.
[Authorize(Roles = Roller.Sef)]
public class UrunlerController : Controller
{
    private const long AzamiBoyut = 4 * 1024 * 1024; // 4 MB
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly UygulamaDbContext _db;
    private readonly IWebHostEnvironment _ortam;

    public UrunlerController(UygulamaDbContext db, IWebHostEnvironment ortam)
    {
        _db = db;
        _ortam = ortam;
    }

    public async Task<IActionResult> Index(string? ara)
    {
        var sorgu = _db.Urunler.Include(u => u.Kategori).AsQueryable();
        if (!string.IsNullOrWhiteSpace(ara))
            sorgu = sorgu.Where(u => u.Ad.Contains(ara));

        ViewData["Ara"] = ara;
        var urunler = await sorgu.ToListAsync();
        return View(urunler.OrderBy(u => u.Kategori!.Sira).ThenBy(u => u.Ad).ToList());
    }

    public async Task<IActionResult> Create()
    {
        await KategorileriHazirlaAsync();
        return View(new Urun());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Urun urun, IFormFile? gorsel)
    {
        if (gorsel != null) GorseliDogrula(gorsel);
        if (!ModelState.IsValid)
        {
            await KategorileriHazirlaAsync();
            return View(urun);
        }
        if (gorsel != null) urun.GorselYolu = await GorseliKaydetAsync(gorsel);
        _db.Urunler.Add(urun);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"{urun.Ad} menüye eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var urun = await _db.Urunler.FindAsync(id);
        if (urun == null) return NotFound();
        await KategorileriHazirlaAsync();
        await SecenekleriHazirlaAsync(id);
        return View(urun);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Urun urun, IFormFile? gorsel, bool gorseliKaldir = false)
    {
        if (id != urun.Id) return NotFound();
        if (gorsel != null) GorseliDogrula(gorsel);
        if (!ModelState.IsValid)
        {
            await KategorileriHazirlaAsync();
            await SecenekleriHazirlaAsync(id);
            return View(urun);
        }
        // Eski fotoğraf yolu veritabanından okunur (formdaki gizli alana güvenilmez).
        var eskiYol = await _db.Urunler.Where(u => u.Id == id).Select(u => u.GorselYolu).FirstOrDefaultAsync();
        urun.GorselYolu = eskiYol;
        if (gorsel != null || gorseliKaldir)
        {
            YuklenenGorseliSil(eskiYol);
            urun.GorselYolu = gorsel != null ? await GorseliKaydetAsync(gorsel) : null;
        }

        _db.Urunler.Update(urun);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"{urun.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Ürün seçenekleri ("Acılı / Acısız", "Ekstra kaşar +35 ₺") ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SecenekEkle(int urunId, string? grup, string? ad, decimal ekFiyat = 0)
    {
        var urun = await _db.Urunler.Include(u => u.Secenekler).FirstOrDefaultAsync(u => u.Id == urunId);
        if (urun == null) return NotFound();

        ad = ad?.Trim();
        grup = string.IsNullOrWhiteSpace(grup) ? null : grup.Trim();
        string? hata = null;
        if (string.IsNullOrEmpty(ad) || ad.Length > 40) hata = "Seçenek adı 1 ile 40 karakter arasında olmalı.";
        else if (grup?.Length > 30) hata = "Grup adı en fazla 30 karakter olabilir.";
        else if (ekFiyat < 0 || ekFiyat > 10000) hata = "Ek fiyat 0 ile 10.000 ₺ arasında olmalı.";
        else if (urun.Secenekler.Count >= 20) hata = "Bir ürüne en fazla 20 seçenek eklenebilir.";
        else if (urun.Secenekler.Any(x => x.Grup == grup && string.Equals(x.Ad, ad, StringComparison.CurrentCultureIgnoreCase)))
            hata = $"\"{ad}\" seçeneği zaten var.";

        if (hata != null) TempData["Hata"] = hata;
        else
        {
            urun.Secenekler.Add(new UrunSecenegi
            {
                Grup = grup,
                Ad = ad!,
                EkFiyat = Math.Round(ekFiyat, 2),
                Sira = urun.Secenekler.Select(x => x.Sira).DefaultIfEmpty(0).Max() + 1
            });
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = $"{urun.Ad} için \"{ad}\" seçeneği eklendi.";
        }
        return Redirect(Url.Action(nameof(Edit), new { id = urunId }) + "#secenekler");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SecenekSil(int id)
    {
        var secenek = await _db.UrunSecenekleri.FindAsync(id);
        if (secenek == null) return NotFound();
        // Verilmiş siparişlerde seçenek adı kalemde yazılı olduğu için eski fişler etkilenmez.
        _db.UrunSecenekleri.Remove(secenek);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"\"{secenek.Ad}\" seçeneği kaldırıldı.";
        return Redirect(Url.Action(nameof(Edit), new { id = secenek.UrunId }) + "#secenekler");
    }

    private async Task SecenekleriHazirlaAsync(int urunId) =>
        ViewBag.Secenekler = await _db.UrunSecenekleri.Where(x => x.UrunId == urunId)
            .OrderBy(x => x.Grup == null).ThenBy(x => x.Grup).ThenBy(x => x.Sira).ToListAsync();

    // Tek tıkla "tükendi" / "tekrar var" (müşteri menüsünden anında kalkar).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AktiflikDegistir(int id)
    {
        var urun = await _db.Urunler.FindAsync(id);
        if (urun == null) return NotFound();
        urun.Aktif = !urun.Aktif;
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = urun.Aktif ? $"{urun.Ad} tekrar menüde." : $"{urun.Ad} tükendi olarak işaretlendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var urun = await _db.Urunler.Include(u => u.Kategori).FirstOrDefaultAsync(u => u.Id == id);
        return urun == null ? NotFound() : View(urun);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var urun = await _db.Urunler.FindAsync(id);
        if (urun == null) return NotFound();
        // Eski adisyonlardaki kalemler silinmez; ad ve fiyat kalemde saklı olduğu için fişler bozulmaz.
        YuklenenGorseliSil(urun.GorselYolu);
        _db.Urunler.Remove(urun);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"{urun.Ad} menüden silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Fotoğraf yükleme ----------

    private void GorseliDogrula(IFormFile dosya)
    {
        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
            ModelState.AddModelError("gorsel", "Fotoğraf JPG, PNG ya da WEBP olmalı.");
        else if (dosya.Length > AzamiBoyut)
            ModelState.AddModelError("gorsel", "Fotoğraf en fazla 4 MB olabilir.");
        else if (!ResimMi(dosya))
            ModelState.AddModelError("gorsel", "Dosya bir resim gibi görünmüyor.");
    }

    // Uzantıya değil dosyanın ilk baytlarına bakılır; adı .jpg yapılmış başka bir dosya kabul edilmez.
    private static bool ResimMi(IFormFile dosya)
    {
        Span<byte> bas = stackalloc byte[12];
        using var akis = dosya.OpenReadStream();
        if (akis.Read(bas) < 12) return false;
        var jpg = bas[0] == 0xFF && bas[1] == 0xD8;
        var png = bas[0] == 0x89 && bas[1] == 0x50 && bas[2] == 0x4E && bas[3] == 0x47;
        var webp = bas[0] == 'R' && bas[1] == 'I' && bas[2] == 'F' && bas[3] == 'F' && bas[8] == 'W' && bas[9] == 'E' && bas[10] == 'B' && bas[11] == 'P';
        return jpg || png || webp;
    }

    private async Task<string> GorseliKaydetAsync(IFormFile dosya)
    {
        var klasor = Path.Combine(_ortam.WebRootPath, "uploads", "urunler");
        Directory.CreateDirectory(klasor);
        // Dosya adı kullanıcıdan alınmaz, rastgele üretilir.
        var ad = $"{Guid.NewGuid():N}{Path.GetExtension(dosya.FileName).ToLowerInvariant()}";
        await using var hedef = System.IO.File.Create(Path.Combine(klasor, ad));
        await dosya.CopyToAsync(hedef);
        return $"/uploads/urunler/{ad}";
    }

    // Sadece sonradan yüklenen fotoğraflar silinir; hazır menü fotoğraflarına dokunulmaz.
    private void YuklenenGorseliSil(string? yol)
    {
        if (string.IsNullOrEmpty(yol) || !yol.StartsWith("/uploads/urunler/")) return;
        var tam = Path.Combine(_ortam.WebRootPath, "uploads", "urunler", Path.GetFileName(yol));
        if (System.IO.File.Exists(tam)) System.IO.File.Delete(tam);
    }

    private async Task KategorileriHazirlaAsync() =>
        ViewBag.Kategoriler = new SelectList(await _db.Kategoriler.OrderBy(k => k.Sira).ToListAsync(), "Id", "Ad");
}

// Menü kategorileri.
[Authorize(Roles = Roller.Sef)]
public class KategorilerController : Controller
{
    private readonly UygulamaDbContext _db;
    public KategorilerController(UygulamaDbContext db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.Kategoriler.Include(k => k.Urunler).OrderBy(k => k.Sira).ToListAsync());

    public async Task<IActionResult> Create() =>
        View(new Kategori { Sira = (await _db.Kategoriler.MaxAsync(k => (int?)k.Sira) ?? 0) + 1 });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Kategori kategori)
    {
        if (!ModelState.IsValid) return View(kategori);
        _db.Kategoriler.Add(kategori);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"{kategori.Ad} kategorisi eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var kategori = await _db.Kategoriler.FindAsync(id);
        return kategori == null ? NotFound() : View(kategori);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Kategori kategori)
    {
        if (id != kategori.Id) return NotFound();
        if (!ModelState.IsValid) return View(kategori);
        _db.Kategoriler.Update(kategori);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Kategori güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var kategori = await _db.Kategoriler.Include(k => k.Urunler).FirstOrDefaultAsync(k => k.Id == id);
        return kategori == null ? NotFound() : View(kategori);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var kategori = await _db.Kategoriler.Include(k => k.Urunler).FirstOrDefaultAsync(k => k.Id == id);
        if (kategori == null) return NotFound();

        if (kategori.Urunler.Any())
        {
            TempData["Hata"] = "Bu kategoride ürün var. Önce ürünleri silin ya da başka kategoriye taşıyın.";
            return RedirectToAction(nameof(Index));
        }

        _db.Kategoriler.Remove(kategori);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Kategori silindi.";
        return RedirectToAction(nameof(Index));
    }
}
