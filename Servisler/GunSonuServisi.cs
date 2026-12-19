using Microsoft.EntityFrameworkCore;
using RestoranSistemi.Data;
using RestoranSistemi.Models;

namespace RestoranSistemi.Servisler;

// X ve Z raporunun içeriği. İkisi aynı hesabı kullanır:
// X raporu dönemin o ana kadarki durumudur, günü kapatmaz; Z raporu günü kapatır ve kaydedilir.
public class GunRaporu
{
    public int? ZNo { get; init; }
    public DateTime Baslangic { get; init; }
    public DateTime Bitis { get; init; }
    public string? Personel { get; init; }

    public int HesapSayisi { get; init; }
    public int OdemeSayisi { get; init; }
    public decimal NakitToplam { get; init; }
    public decimal KartToplam { get; init; }
    public decimal IndirimToplam { get; init; }
    public int IptalSayisi { get; init; }
    public decimal IptalTutari { get; init; }

    public List<(string Ad, int Adet, decimal Tutar)> UrunSatislari { get; init; } = new();
    public List<(string Ad, int Sayi, decimal Tutar)> Personeller { get; init; } = new();
    // Gün sonunu engelleyen açık hesaplar (yalnızca X raporunda dolu).
    public List<(int MasaId, int MasaNo, decimal Toplam)> AcikHesaplar { get; init; } = new();

    public decimal Toplam => NakitToplam + KartToplam;
    // Fiyatlar %10 KDV dahil; KDV içinden ayrılır.
    public decimal Kdv => Math.Round(Toplam * 10m / 110m, 2);
    public decimal Matrah => Toplam - Kdv;
    public decimal OrtalamaHesap => HesapSayisi == 0 ? 0 : Math.Round(Toplam / HesapSayisi, 2);
}

public class GunSonuServisi
{
    private readonly UygulamaDbContext _db;
    public GunSonuServisi(UygulamaDbContext db) => _db = db;

    // Açık dönemin başlangıcı: son gün sonunun bitişi. Hiç gün sonu alınmadıysa ilk kaydın zamanı.
    public async Task<DateTime> DonemBaslangiciAsync()
    {
        var son = await _db.GunSonlari.OrderByDescending(g => g.Id).Select(g => (DateTime?)g.Bitis).FirstOrDefaultAsync();
        if (son.HasValue) return son.Value;

        var ilkSiparis = await _db.Siparisler.MinAsync(s => (DateTime?)s.Zaman);
        var ilkOdeme = await _db.Odemeler.MinAsync(o => (DateTime?)o.Zaman);
        var ilk = new[] { ilkSiparis, ilkOdeme }.Where(t => t.HasValue).Select(t => t!.Value).DefaultIfEmpty(DateTime.Today).Min();
        return ilk < DateTime.Today ? ilk : DateTime.Today;
    }

    // [baslangic, bitis) aralığının raporu. Kasa ödemelerin alındığı ana göre sayılır,
    // ürün satışları ve indirim o aralıkta kapanan hesaplardan gelir.
    public async Task<GunRaporu> HesaplaAsync(DateTime baslangic, DateTime bitis, int? zNo = null, string? personel = null, bool acikHesaplar = false)
    {
        var odemeler = await _db.Odemeler.Where(o => o.Zaman >= baslangic && o.Zaman < bitis).ToListAsync();

        var adisyonlar = await _db.Adisyonlar
            .Include(a => a.Siparisler).ThenInclude(s => s.Kalemler)
            .Where(a => a.Durum == AdisyonDurumu.Kapandi && a.KapanisZamani >= baslangic && a.KapanisZamani < bitis)
            .ToListAsync();

        // SQLite decimal toplamayı SQL içinde yapamaz; tutarlar bellekte toplanır.
        var iptaller = (await _db.Siparisler
            .Include(s => s.Kalemler)
            .Where(s => s.Durum == SiparisDurumu.Iptal && s.Zaman >= baslangic && s.Zaman < bitis)
            .ToListAsync())
            .Select(s => s.Kalemler.Sum(k => k.Adet * k.BirimFiyat))
            .ToList();

        var acik = new List<(int, int, decimal)>();
        if (acikHesaplar)
        {
            var liste = await _db.Adisyonlar
                .Include(a => a.Masa)
                .Include(a => a.Siparisler).ThenInclude(s => s.Kalemler)
                .Where(a => a.Durum == AdisyonDurumu.Acik)
                .ToListAsync();
            acik = liste.OrderBy(a => a.Masa!.No).Select(a => (a.MasaId, a.Masa!.No, a.Toplam)).ToList();
        }

        return new GunRaporu
        {
            ZNo = zNo,
            Baslangic = baslangic,
            Bitis = bitis,
            Personel = personel,
            HesapSayisi = adisyonlar.Count,
            OdemeSayisi = odemeler.Count,
            NakitToplam = odemeler.Where(o => o.Yontem == OdemeYontemi.Nakit).Sum(o => o.Tutar),
            KartToplam = odemeler.Where(o => o.Yontem == OdemeYontemi.Kart).Sum(o => o.Tutar),
            IndirimToplam = adisyonlar.Sum(a => a.Indirim),
            IptalSayisi = iptaller.Count,
            IptalTutari = iptaller.Sum(),
            UrunSatislari = adisyonlar
                .SelectMany(a => a.Siparisler.Where(s => s.Durum != SiparisDurumu.Iptal))
                .SelectMany(s => s.Kalemler)
                .GroupBy(k => k.UrunAdi)
                .Select(g => (g.Key, g.Sum(k => k.Adet), g.Sum(k => k.Adet * k.BirimFiyat)))
                .OrderByDescending(x => x.Item3).ThenBy(x => x.Key)
                .ToList(),
            Personeller = odemeler
                .GroupBy(o => string.IsNullOrWhiteSpace(o.Personel) ? "Belirtilmemiş" : o.Personel!)
                .Select(g => (g.Key, g.Count(), g.Sum(o => o.Tutar)))
                .OrderByDescending(x => x.Item3)
                .ToList(),
            AcikHesaplar = acik
        };
    }

    // Kayıtlı bir Z raporunu yeniden üretir (yazdırma ve geçmiş için).
    public async Task<GunRaporu?> ZRaporuAsync(int id)
    {
        var z = await _db.GunSonlari.FindAsync(id);
        return z == null ? null : await HesaplaAsync(z.Baslangic, z.Bitis, z.Id, z.Personel);
    }
}
