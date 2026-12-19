using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestoranSistemi.Data;
using RestoranSistemi.Models;
using RestoranSistemi.Servisler;
using RestoranSistemi.ViewModels;

namespace RestoranSistemi.Controllers;

// Şeflerin ekranı. Yeni siparişler buraya anında düşer:
// Sırada -> Hazırlanıyor -> Servise hazır
[Authorize(Roles = Roller.Sef)]
public class MutfakController : Controller
{
    private readonly UygulamaDbContext _db;
    private readonly BildirimServisi _bildirim;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public MutfakController(UygulamaDbContext db, BildirimServisi bildirim, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _db = db;
        _bildirim = bildirim;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    public async Task<IActionResult> Index() => View(await PanoAsync());

    // SignalR mesajı gelince sayfa sadece bu bölümü yeniden çeker.
    public async Task<IActionResult> Pano() => PartialView("_Pano", await PanoAsync());

    private async Task<MutfakViewModel> PanoAsync()
    {
        var sinir = DateTime.Now.AddHours(-12);
        var siparisler = await _db.Siparisler
            .Include(s => s.Kalemler)
            .Include(s => s.Adisyon).ThenInclude(a => a!.Masa)
            .Where(s => s.Zaman > sinir && (s.Durum == SiparisDurumu.Yeni || s.Durum == SiparisDurumu.Hazirlaniyor || s.Durum == SiparisDurumu.Hazir))
            .OrderBy(s => s.Zaman)
            .ToListAsync();

        return new MutfakViewModel
        {
            Yeni = siparisler.Where(s => s.Durum == SiparisDurumu.Yeni).ToList(),
            Hazirlaniyor = siparisler.Where(s => s.Durum == SiparisDurumu.Hazirlaniyor).ToList(),
            Hazir = siparisler.Where(s => s.Durum == SiparisDurumu.Hazir).OrderByDescending(s => s.HazirZamani).ToList()
        };
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Basla(int id)
    {
        var siparis = await SiparisGetirAsync(id);
        if (siparis == null) return NotFound();

        if (siparis.Durum == SiparisDurumu.Yeni)
        {
            var sef = await _kullaniciYoneticisi.GetUserAsync(User);
            siparis.Durum = SiparisDurumu.Hazirlaniyor;
            siparis.HazirlayanSef = sef?.AdSoyad;
            siparis.BaslamaZamani = DateTime.Now;
            await KaydetVeDuyurAsync(siparis);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Hazir(int id)
    {
        var siparis = await SiparisGetirAsync(id);
        if (siparis == null) return NotFound();

        if (siparis.Durum is SiparisDurumu.Yeni or SiparisDurumu.Hazirlaniyor)
        {
            if (siparis.HazirlayanSef == null)
                siparis.HazirlayanSef = (await _kullaniciYoneticisi.GetUserAsync(User))?.AdSoyad;
            siparis.Durum = SiparisDurumu.Hazir;
            siparis.HazirZamani = DateTime.Now;
            await KaydetVeDuyurAsync(siparis, "hazir");
        }
        return RedirectToAction(nameof(Index));
    }

    // Malzeme bittiyse şef siparişi iptal eder; tutar hesaba yazılmaz.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var siparis = await SiparisGetirAsync(id);
        if (siparis == null) return NotFound();

        if (siparis.Durum is SiparisDurumu.Yeni or SiparisDurumu.Hazirlaniyor)
        {
            // Bölünmüş hesapta bu siparişin parası alındıysa iptal, hesabı ödenenin altına düşürür.
            var adisyon = await _db.Adisyonlar.Include(a => a.Siparisler).ThenInclude(s => s.Kalemler).Include(a => a.Odemeler)
                .FirstAsync(a => a.Id == siparis.AdisyonId);
            var hedef = adisyon.Siparisler.First(s => s.Id == siparis.Id);
            if (hedef.Kalemler.Any(k => k.OdenenAdet > 0) || adisyon.Toplam - hedef.Toplam < adisyon.Odenen)
            {
                TempData["Hata"] = $"Masa {siparis.Adisyon!.Masa!.No} bu siparişin ödemesini yaptı. İptal için garsonla görüşün.";
                return RedirectToAction(nameof(Index));
            }
            siparis.Durum = SiparisDurumu.Iptal;
            await KaydetVeDuyurAsync(siparis, "iptal");
            TempData["Mesaj"] = $"Masa {siparis.Adisyon!.Masa!.No} siparişi iptal edildi.";
        }
        return RedirectToAction(nameof(Index));
    }

    private Task<Siparis?> SiparisGetirAsync(int id) =>
        _db.Siparisler.Include(s => s.Adisyon).ThenInclude(a => a!.Masa).FirstOrDefaultAsync(s => s.Id == id);

    private async Task KaydetVeDuyurAsync(Siparis siparis, string olay = "durum")
    {
        await _db.SaveChangesAsync();
        await _bildirim.DuyurAsync(siparis.Adisyon!.Masa!.Kod, olay, siparis.Adisyon.Masa.No);
    }
}
