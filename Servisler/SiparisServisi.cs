using Microsoft.EntityFrameworkCore;
using RestoranSistemi.Data;
using RestoranSistemi.Models;
using RestoranSistemi.ViewModels;

namespace RestoranSistemi.Servisler;

// Sipariş oluşturma kuralları tek yerde: hem müşteri (QR) hem garson buradan sipariş açar.
public class SiparisServisi
{
    public const int AzamiAdet = 20;

    private readonly UygulamaDbContext _db;
    private readonly BildirimServisi _bildirim;
    private readonly KampanyaServisi _kampanyalar;

    public SiparisServisi(UygulamaDbContext db, BildirimServisi bildirim, KampanyaServisi kampanyalar)
    {
        _db = db;
        _bildirim = bildirim;
        _kampanyalar = kampanyalar;
    }

    // Masanın açık adisyonu yoksa yenisini açar. Bir masada aynı anda tek açık adisyon olur.
    public async Task<Adisyon> AcikAdisyonAsync(Masa masa)
    {
        var adisyon = await _db.Adisyonlar.FirstOrDefaultAsync(a => a.MasaId == masa.Id && a.Durum == AdisyonDurumu.Acik);
        if (adisyon != null) return adisyon;

        adisyon = new Adisyon { MasaId = masa.Id };
        _db.Adisyonlar.Add(adisyon);
        return adisyon;
    }

    // Sepeti doğrular ve mutfağa düşen siparişi oluşturur.
    // Fiyatlar tarayıcıdan değil veritabanından okunur; böylece kimse fiyatı değiştiremez.
    // Seçenek ek ücretleri ve o saatte geçerli kampanyalar da burada uygulanır.
    public async Task<(Siparis? siparis, string? hata)> OlusturAsync(
        Masa masa, IEnumerable<SepetKalemi> sepet, string? not, SiparisKaynagi kaynak, string? musteriId)
    {
        // Aynı ürün, aynı seçenekler ve aynı notla iki kez eklendiyse tek satır olur;
        // "soğansız" bir pide ile normal pide ayrı satırda kalır.
        var kalemler = sepet
            .Where(k => k.Adet > 0 && (k.UrunId.HasValue || k.KampanyaId.HasValue))
            .Select(k => new
            {
                k.UrunId,
                KampanyaId = k.UrunId.HasValue ? null : k.KampanyaId,
                Secenekler = k.UrunId.HasValue ? (k.Secenekler ?? new()).Distinct().OrderBy(x => x).ToList() : new List<int>(),
                Not = Kirp(k.Not, 120),
                k.Adet
            })
            .GroupBy(k => (k.UrunId, k.KampanyaId, string.Join(',', k.Secenekler), k.Not))
            .Select(g => new { g.First().UrunId, g.First().KampanyaId, g.First().Secenekler, g.First().Not, Adet = g.Sum(k => k.Adet) })
            .ToList();

        if (kalemler.Count == 0) return (null, "Sepet boş.");
        if (kalemler.Count > 30) return (null, "Bir siparişte en fazla 30 farklı satır olabilir.");
        if (kalemler.Any(k => k.Adet > AzamiAdet)) return (null, $"Bir üründen en fazla {AzamiAdet} adet sipariş verilebilir.");

        var urunIdleri = kalemler.Where(k => k.UrunId.HasValue).Select(k => k.UrunId!.Value).ToList();
        var urunler = await _db.Urunler.Include(u => u.Secenekler)
            .Where(u => urunIdleri.Contains(u.Id)).ToDictionaryAsync(u => u.Id);
        var tablo = await _kampanyalar.TabloAsync();

        var siparis = new Siparis
        {
            Kaynak = kaynak,
            MusteriId = musteriId,
            Not = Kirp(not, 200)
        };

        foreach (var k in kalemler)
        {
            if (k.UrunId.HasValue)
            {
                if (!urunler.TryGetValue(k.UrunId.Value, out var urun))
                    return (null, "Sepetteki bir ürün artık menüde yok. Sepeti kontrol edin.");
                if (!urun.Aktif)
                    return (null, $"{urun.Ad} şu an hazırlanamıyor. Sepetten çıkarıp tekrar deneyin.");

                var (secilen, secHata) = SecenekleriDogrula(urun, k.Secenekler);
                if (secHata != null) return (null, secHata);

                var ek = secilen.Sum(x => x.EkFiyat);
                var kampanya = tablo.Indirim(urun.Id);
                siparis.Kalemler.Add(new SiparisKalemi
                {
                    UrunId = urun.Id,
                    UrunAdi = urun.Ad,
                    Secenekler = secilen.Count == 0 ? null : string.Join(", ", secilen.Select(x => x.Ad)),
                    Not = k.Not,
                    // İndirim ürünün kendi fiyatına uygulanır, ekstra kaşar gibi eklemelere uygulanmaz.
                    BirimFiyat = tablo.Fiyat(urun) + ek,
                    ListeFiyati = kampanya == null ? null : urun.Fiyat + ek,
                    KampanyaAdi = kampanya?.Ad,
                    Adet = k.Adet
                });
            }
            else
            {
                var paket = tablo.Paketler.FirstOrDefault(p => p.Id == k.KampanyaId);
                if (paket == null || paket.PaketFiyati == null)
                    return (null, "Sepetteki bir menü paketi artık yok. Sepeti kontrol edin.");
                if (!paket.SaatUygun(tablo.An))
                    return (null, $"{paket.Ad} yalnızca {paket.SaatMetni} arasında geçerli. Sepetten çıkarıp tekrar deneyin.");
                var pasif = paket.Urunler.FirstOrDefault(u => u.Urun == null || !u.Urun.Aktif);
                if (pasif != null || paket.Urunler.Count == 0)
                    return (null, $"{paket.Ad} içindeki bir ürün şu an hazırlanamıyor.");

                siparis.Kalemler.Add(new SiparisKalemi
                {
                    UrunAdi = Kirp(paket.Ad + " (paket)", 80)!,
                    Secenekler = Kirp(FiyatTablosu.PaketIcerigi(paket), 250),
                    Not = k.Not,
                    BirimFiyat = paket.PaketFiyati.Value,
                    ListeFiyati = FiyatTablosu.PaketListeFiyati(paket),
                    KampanyaAdi = paket.Ad,
                    Adet = k.Adet
                });
            }
        }

        var adisyon = await AcikAdisyonAsync(masa);
        // QR'ı doğrudan okutup sipariş veren masa da dolu sayılır.
        masa.OturmaZamani ??= DateTime.Now;
        adisyon.Siparisler.Add(siparis);
        await _db.SaveChangesAsync();

        await _bildirim.DuyurAsync(masa.Kod, "yeni-siparis", masa.No);
        return (siparis, null);
    }

    // Seçeneklerin bu ürüne ait olduğunu ve her gruptan en fazla bir seçim yapıldığını denetler.
    // Gruptan hiç seçim yoksa ilk seçenek varsayılır (ör. köfte "Orta pişmiş" yerine ilk sıradaki).
    public static (List<UrunSecenegi> secilen, string? hata) SecenekleriDogrula(Urun urun, IReadOnlyCollection<int> idler)
    {
        var secilen = urun.Secenekler.Where(s => idler.Contains(s.Id)).ToList();
        if (secilen.Count != idler.Count)
            return (secilen, $"{urun.Ad} için seçilen bir seçenek artık yok. Ürünü sepetten çıkarıp tekrar ekleyin.");

        foreach (var grup in urun.Secenekler.Where(s => s.Grup != null).GroupBy(s => s.Grup!))
        {
            var grupta = secilen.Count(s => s.Grup == grup.Key);
            if (grupta > 1) return (secilen, $"{urun.Ad} için \"{grup.Key}\" seçeneklerinden yalnızca biri seçilebilir.");
            if (grupta == 0) secilen.Add(grup.OrderBy(s => s.Sira).First());
        }
        return (secilen.OrderBy(s => s.Grup == null).ThenBy(s => s.Sira).ToList(), null);
    }

    private static string? Kirp(string? metin, int uzunluk)
    {
        if (string.IsNullOrWhiteSpace(metin)) return null;
        metin = metin.Trim();
        return metin.Length <= uzunluk ? metin : metin[..uzunluk];
    }
}
