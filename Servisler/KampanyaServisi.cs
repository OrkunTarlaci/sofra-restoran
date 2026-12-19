using Microsoft.EntityFrameworkCore;
using RestoranSistemi.Data;
using RestoranSistemi.Models;

namespace RestoranSistemi.Servisler;

// Kampanya kuralları tek yerde: menü bu servisle indirimli fiyatı gösterir,
// sipariş servisi aynı servisle fiyatı hesaplar. Böylece ekranda görülen fiyat ile
// hesaba yazılan fiyat hiçbir zaman ayrışmaz.
public class KampanyaServisi
{
    private readonly UygulamaDbContext _db;

    public KampanyaServisi(UygulamaDbContext db) => _db = db;

    // Yayındaki bütün kampanyaları ürünleriyle yükler; saat kontrolü FiyatTablosu'nda yapılır.
    public async Task<FiyatTablosu> TabloAsync(DateTime? an = null)
    {
        var kampanyalar = await _db.Kampanyalar
            .Include(k => k.Urunler).ThenInclude(ku => ku.Urun)
            .Where(k => k.Aktif)
            .OrderBy(k => k.Ad)
            .ToListAsync();
        return new FiyatTablosu(kampanyalar, an ?? DateTime.Now);
    }

    // %20 indirim: 420 ₺ -> 336 ₺. Kuruş yuvarlaması yukarı/aşağı yarıdan yapılır.
    public static decimal Indirimli(decimal fiyat, int yuzde) =>
        Math.Round(fiyat * (100 - yuzde) / 100m, 2, MidpointRounding.AwayFromZero);
}

public class FiyatTablosu
{
    public DateTime An { get; }

    // Yayındaki bütün kampanyalar (saati gelmemiş olanlar dahil, menüde "15:00'te başlar" diye gösterilir).
    public List<Kampanya> Hepsi { get; }

    public FiyatTablosu(List<Kampanya> kampanyalar, DateTime an)
    {
        Hepsi = kampanyalar;
        An = an;
    }

    public IEnumerable<Kampanya> Paketler => Hepsi.Where(k => k.Tur == KampanyaTuru.MenuPaketi);

    // Bir ürüne şu an uygulanan en yüksek indirim. Birden fazla kampanya çakışırsa müşteri lehine olan seçilir.
    public Kampanya? Indirim(int urunId) => Hepsi
        .Where(k => k.Tur == KampanyaTuru.UrunIndirimi && k.IndirimYuzde > 0 && k.SaatUygun(An) && k.Urunler.Any(u => u.UrunId == urunId))
        .OrderByDescending(k => k.IndirimYuzde)
        .FirstOrDefault();

    public decimal Fiyat(Urun urun)
    {
        var k = Indirim(urun.Id);
        return k == null ? urun.Fiyat : KampanyaServisi.Indirimli(urun.Fiyat, k.IndirimYuzde!.Value);
    }

    // Paketin içindeki ürünlerin tek tek alınsaydı tutacağı fiyat (kazancı göstermek için).
    public static decimal PaketListeFiyati(Kampanya paket) => paket.Urunler.Sum(u => (u.Urun?.Fiyat ?? 0) * u.Adet);

    public static string PaketIcerigi(Kampanya paket) =>
        string.Join(", ", paket.Urunler.OrderBy(u => u.Id).Select(u => $"{u.Adet}× {u.Urun?.Ad}"));
}
