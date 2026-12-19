using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestoranSistemi.Data;
using RestoranSistemi.Models;
using RestoranSistemi.Servisler;
using RestoranSistemi.ViewModels;

namespace RestoranSistemi.Controllers;

// İndirim ve menü paketi kampanyaları: ekleme, listeleme, güncelleme, silme. Şefler yönetir.
[Authorize(Roles = Roller.Sef)]
public class KampanyalarController : Controller
{
    private readonly UygulamaDbContext _db;

    public KampanyalarController(UygulamaDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var kampanyalar = await _db.Kampanyalar
            .Include(k => k.Urunler).ThenInclude(u => u.Urun)
            .OrderByDescending(k => k.Aktif).ThenBy(k => k.Ad)
            .ToListAsync();
        return View(kampanyalar);
    }

    public async Task<IActionResult> Create() =>
        View(await FormHazirlaAsync(new Kampanya { Tur = KampanyaTuru.MenuPaketi }, new Dictionary<int, int>()));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Kampanya kampanya, Dictionary<int, int>? adet)
    {
        adet ??= new();
        await DogrulaAsync(kampanya, adet);
        if (!ModelState.IsValid) return View(await FormHazirlaAsync(kampanya, adet));

        UrunleriYaz(kampanya, adet);
        _db.Kampanyalar.Add(kampanya);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"{kampanya.Ad} kampanyası eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var kampanya = await _db.Kampanyalar.Include(k => k.Urunler).FirstOrDefaultAsync(k => k.Id == id);
        if (kampanya == null) return NotFound();
        return View(await FormHazirlaAsync(kampanya, kampanya.Urunler.ToDictionary(u => u.UrunId, u => u.Adet)));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Kampanya form, Dictionary<int, int>? adet)
    {
        var kampanya = await _db.Kampanyalar.Include(k => k.Urunler).FirstOrDefaultAsync(k => k.Id == id);
        if (kampanya == null) return NotFound();
        adet ??= new();
        form.Id = id;
        await DogrulaAsync(form, adet);
        if (!ModelState.IsValid) return View(await FormHazirlaAsync(form, adet));

        kampanya.Ad = form.Ad;
        kampanya.Aciklama = form.Aciklama;
        kampanya.Tur = form.Tur;
        kampanya.IndirimYuzde = form.IndirimYuzde;
        kampanya.PaketFiyati = form.PaketFiyati;
        kampanya.BaslangicSaati = form.BaslangicSaati;
        kampanya.BitisSaati = form.BitisSaati;
        kampanya.Aktif = form.Aktif;
        _db.KampanyaUrunleri.RemoveRange(kampanya.Urunler);
        UrunleriYaz(kampanya, adet);

        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"{kampanya.Ad} kampanyası güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // Tek tıkla yayına al / yayından kaldır.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AktiflikDegistir(int id)
    {
        var kampanya = await _db.Kampanyalar.FindAsync(id);
        if (kampanya == null) return NotFound();
        kampanya.Aktif = !kampanya.Aktif;
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = kampanya.Aktif ? $"{kampanya.Ad} yayında." : $"{kampanya.Ad} yayından kaldırıldı.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var kampanya = await _db.Kampanyalar.FindAsync(id);
        if (kampanya == null) return NotFound();
        // Verilmiş siparişlerde kampanya adı ve indirimli fiyat kalemde saklı; eski fişler bozulmaz.
        _db.Kampanyalar.Remove(kampanya);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"{kampanya.Ad} kampanyası silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task DogrulaAsync(Kampanya k, Dictionary<int, int> adet)
    {
        // Kampanya.Urunler formdan gelmez, ürünler "adet" sözlüğüyle gelir.
        ModelState.Remove(nameof(Kampanya.Urunler));

        var secili = adet.Where(x => x.Value > 0).ToDictionary(x => x.Key, x => Math.Min(x.Value, 10));
        var urunler = await _db.Urunler.Where(u => secili.Keys.Contains(u.Id)).ToListAsync();
        if (urunler.Count != secili.Count) ModelState.AddModelError("", "Seçilen bir ürün artık menüde yok.");

        if (k.Tur == KampanyaTuru.UrunIndirimi)
        {
            k.PaketFiyati = null;
            if (k.IndirimYuzde is null) ModelState.AddModelError(nameof(k.IndirimYuzde), "İndirim yüzdesini yazın.");
            if (secili.Count == 0) ModelState.AddModelError("", "İndirimin uygulanacağı en az bir ürün seçin.");
        }
        else
        {
            k.IndirimYuzde = null;
            if (k.PaketFiyati is null) ModelState.AddModelError(nameof(k.PaketFiyati), "Paket fiyatını yazın.");
            if (secili.Values.Sum() < 2) ModelState.AddModelError("", "Menü paketinde en az iki ürün olmalı.");
            var liste = urunler.Sum(u => u.Fiyat * secili.GetValueOrDefault(u.Id));
            if (k.PaketFiyati.HasValue && liste > 0 && k.PaketFiyati >= liste)
                ModelState.AddModelError(nameof(k.PaketFiyati), $"Paket fiyatı, ürünlerin tek tek toplamından ({Bicim.Para(liste)}) düşük olmalı.");
        }

        if (k.BaslangicSaati.HasValue != k.BitisSaati.HasValue)
            ModelState.AddModelError(nameof(k.BitisSaati), "Saat aralığı için başlangıç ve bitişi birlikte yazın ya da ikisini de boş bırakın.");
        else if (k.BaslangicSaati.HasValue && k.BaslangicSaati == k.BitisSaati)
            ModelState.AddModelError(nameof(k.BitisSaati), "Başlangıç ve bitiş saati aynı olamaz.");
    }

    private static void UrunleriYaz(Kampanya k, Dictionary<int, int> adet)
    {
        foreach (var (urunId, sayi) in adet.Where(x => x.Value > 0))
            k.Urunler.Add(new KampanyaUrunu
            {
                UrunId = urunId,
                // İndirimde adet anlamsız, 1 yazılır; pakette paketin içindeki adettir.
                Adet = k.Tur == KampanyaTuru.UrunIndirimi ? 1 : Math.Min(sayi, 10)
            });
    }

    private async Task<KampanyaFormuViewModel> FormHazirlaAsync(Kampanya kampanya, Dictionary<int, int> adet) => new()
    {
        Kampanya = kampanya,
        Adetler = adet,
        Kategoriler = await _db.Kategoriler
            .Include(k => k.Urunler.OrderBy(u => u.Ad))
            .OrderBy(k => k.Sira)
            .ToListAsync()
    };
}
