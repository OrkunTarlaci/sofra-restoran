using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestoranSistemi.Data;
using RestoranSistemi.Models;
using RestoranSistemi.Servisler;

namespace RestoranSistemi.Controllers;

// Masa tanımları ve QR kodları. Salonu garson yönetir.
[Authorize(Roles = Roller.Garson)]
public class MasalarController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly QrServisi _qr;

    public MasalarController(UygulamaDbContext db, QrServisi qr)
    {
        _db = db;
        _qr = qr;
    }

    public async Task<IActionResult> Index() => View(await _db.Masalar.OrderBy(m => m.No).ToListAsync());

    public async Task<IActionResult> Create() =>
        View(new Masa { No = (await _db.Masalar.MaxAsync(m => (int?)m.No) ?? 0) + 1 });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("No,Bolge,Kapasite")] Masa masa)
    {
        if (await _db.Masalar.AnyAsync(m => m.No == masa.No))
            ModelState.AddModelError(nameof(Masa.No), $"Masa {masa.No} zaten var.");
        if (!ModelState.IsValid) return View(masa);

        masa.Kod = QrServisi.YeniKod();
        _db.Masalar.Add(masa);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"Masa {masa.No} eklendi. QR kodunu yazdırmayı unutmayın.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var masa = await _db.Masalar.FindAsync(id);
        return masa == null ? NotFound() : View(masa);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("No,Bolge,Kapasite")] Masa form)
    {
        var masa = await _db.Masalar.FindAsync(id);
        if (masa == null) return NotFound();

        if (await _db.Masalar.AnyAsync(m => m.No == form.No && m.Id != id))
            ModelState.AddModelError(nameof(Masa.No), $"Masa {form.No} zaten var.");
        if (!ModelState.IsValid)
        {
            form.Id = id;
            form.Kod = masa.Kod;
            return View(form);
        }

        // QR anahtarı formdan gelmez; sadece "Kodu yenile" ile değişir.
        masa.No = form.No;
        masa.Bolge = form.Bolge;
        masa.Kapasite = form.Kapasite;
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"Masa {masa.No} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // Eski QR kartı geçersiz olur (ör. kart çalındıysa ya da dışarıda paylaşıldıysa).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KoduYenile(int id)
    {
        var masa = await _db.Masalar.FindAsync(id);
        if (masa == null) return NotFound();
        masa.Kod = QrServisi.YeniKod();
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"Masa {masa.No} için yeni QR kodu üretildi. Eski kart artık çalışmaz.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var masa = await _db.Masalar.Include(m => m.Adisyonlar).FirstOrDefaultAsync(m => m.Id == id);
        return masa == null ? NotFound() : View(masa);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var masa = await _db.Masalar.Include(m => m.Adisyonlar).FirstOrDefaultAsync(m => m.Id == id);
        if (masa == null) return NotFound();

        if (masa.Adisyonlar.Any())
        {
            TempData["Hata"] = $"Masa {masa.No} adına geçmiş hesap kaydı var, silinemez. Kasa raporları bozulmasın diye bu kayıtlar saklanır.";
            return RedirectToAction(nameof(Index));
        }

        _db.Masalar.Remove(masa);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"Masa {masa.No} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Masalara konacak QR kartlarının yazdırma sayfası.
    public async Task<IActionResult> QrKartlari()
    {
        ViewData["TabanAdres"] = _qr.TabanAdres(Request);
        return View(await _db.Masalar.OrderBy(m => m.No).ToListAsync());
    }
}
