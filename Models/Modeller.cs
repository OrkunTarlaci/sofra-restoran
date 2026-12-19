using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace RestoranSistemi.Models;

// Sistemdeki roller. Sabit olarak tutmak, [Authorize(Roles = ...)] içinde yazım hatasını önler.
public static class Roller
{
    public const string Sef = "Sef";
    public const string Garson = "Garson";
    public const string Musteri = "Musteri";
}

// Identity'nin kullanıcı sınıfını Ad Soyad alanıyla genişletiyoruz.
public class Kullanici : IdentityUser
{
    [StringLength(100)]
    public string AdSoyad { get; set; } = string.Empty;
}

public class Kategori
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Kategori adı zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Kategori adı")]
    public string Ad { get; set; } = string.Empty;

    [Range(0, 99, ErrorMessage = "Sıra 0 ile 99 arasında olmalı.")]
    [Display(Name = "Menüdeki sırası")]
    public int Sira { get; set; }

    public ICollection<Urun> Urunler { get; set; } = new List<Urun>();
}

public class Urun
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ürün adı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Ürün adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(200)]
    [Display(Name = "Kısa açıklama")]
    public string? Aciklama { get; set; }

    [Range(0.01, 100000, ErrorMessage = "Fiyat 0,01 ile 100.000 arasında olmalı.")]
    [Display(Name = "Fiyat (₺)")]
    public decimal Fiyat { get; set; }

    [Range(1, 120, ErrorMessage = "Süre 1 ile 120 dakika arasında olmalı.")]
    [Display(Name = "Hazırlama süresi (dk)")]
    public int HazirlamaSuresiDk { get; set; } = 10;

    // Tükenen ürün pasif yapılır, müşteri menüsünde görünmez.
    [Display(Name = "Menüde göster")]
    public bool Aktif { get; set; } = true;

    // wwwroot altındaki fotoğrafın yolu (ör. /img/menu/urun-7.jpg ya da /uploads/urunler/....jpg)
    [StringLength(200)]
    [ValidateNever]
    public string? GorselYolu { get; set; }

    [Display(Name = "Kategori")]
    [Range(1, int.MaxValue, ErrorMessage = "Bir kategori seçin.")]
    public int KategoriId { get; set; }
    public Kategori? Kategori { get; set; }

    // "Acılı / Acısız", "Ekstra kaşar" gibi müşterinin seçebileceği eklemeler.
    public ICollection<UrunSecenegi> Secenekler { get; set; } = new List<UrunSecenegi>();
}

// Ürün seçeneği. Aynı Grup'taki seçeneklerden yalnızca biri seçilir (ör. Pişme: Az / Orta / İyi).
// Grubu boş olanlar bağımsızdır, istenen kadarı işaretlenir (ör. Ekstra kaşar, Yoğurtsuz).
public class UrunSecenegi
{
    public int Id { get; set; }

    public int UrunId { get; set; }
    public Urun? Urun { get; set; }

    [StringLength(30)]
    [Display(Name = "Grup")]
    public string? Grup { get; set; }

    [Required(ErrorMessage = "Seçenek adı zorunludur.")]
    [StringLength(40)]
    [Display(Name = "Seçenek")]
    public string Ad { get; set; } = string.Empty;

    [Range(0, 10000, ErrorMessage = "Ek fiyat 0 ile 10.000 arasında olmalı.")]
    [Display(Name = "Ek fiyat (₺)")]
    public decimal EkFiyat { get; set; }

    public int Sira { get; set; }
}

public enum KampanyaTuru { UrunIndirimi, MenuPaketi }

// İndirim ya da menü paketi. Saat aralığı boşsa gün boyu geçerlidir.
public class Kampanya
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Kampanya adı zorunludur.")]
    [StringLength(60)]
    [Display(Name = "Kampanya adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(160)]
    [Display(Name = "Kısa açıklama")]
    public string? Aciklama { get; set; }

    [Display(Name = "Türü")]
    public KampanyaTuru Tur { get; set; }

    // Ürün indiriminde yüzde (ör. 20 => %20).
    [Range(1, 90, ErrorMessage = "İndirim %1 ile %90 arasında olmalı.")]
    [Display(Name = "İndirim (%)")]
    public int? IndirimYuzde { get; set; }

    // Menü paketinde paketin toplam fiyatı.
    [Range(1, 100000, ErrorMessage = "Paket fiyatı 1 ile 100.000 arasında olmalı.")]
    [Display(Name = "Paket fiyatı (₺)")]
    public decimal? PaketFiyati { get; set; }

    [Display(Name = "Başlangıç saati")]
    public TimeOnly? BaslangicSaati { get; set; }

    [Display(Name = "Bitiş saati")]
    public TimeOnly? BitisSaati { get; set; }

    [Display(Name = "Yayında")]
    public bool Aktif { get; set; } = true;

    public ICollection<KampanyaUrunu> Urunler { get; set; } = new List<KampanyaUrunu>();

    // Saat aralığı gece yarısını geçebilir (ör. 22:00 - 02:00).
    public bool SaatUygun(DateTime an)
    {
        if (BaslangicSaati == null || BitisSaati == null) return true;
        var saat = TimeOnly.FromDateTime(an);
        return BaslangicSaati <= BitisSaati
            ? saat >= BaslangicSaati && saat < BitisSaati
            : saat >= BaslangicSaati || saat < BitisSaati;
    }

    public bool GecerliMi(DateTime an) => Aktif && SaatUygun(an);

    [NotMapped]
    public string SaatMetni => BaslangicSaati == null || BitisSaati == null
        ? "Gün boyu"
        : $"{BaslangicSaati:HH\\:mm} – {BitisSaati:HH\\:mm}";
}

// Kampanyaya bağlı ürün. Pakette Adet, paketin içinde o üründen kaç tane olduğunu söyler.
public class KampanyaUrunu
{
    public int Id { get; set; }

    public int KampanyaId { get; set; }
    public Kampanya? Kampanya { get; set; }

    public int UrunId { get; set; }
    public Urun? Urun { get; set; }

    [Range(1, 10)]
    public int Adet { get; set; } = 1;
}

public class Masa
{
    public int Id { get; set; }

    [Range(1, 999, ErrorMessage = "Masa numarası 1 ile 999 arasında olmalı.")]
    [Display(Name = "Masa no")]
    public int No { get; set; }

    [Required(ErrorMessage = "Bölge zorunludur.")]
    [StringLength(30)]
    [Display(Name = "Bölge")]
    public string Bolge { get; set; } = "Salon";

    [Range(1, 30, ErrorMessage = "Kapasite 1 ile 30 arasında olmalı.")]
    [Display(Name = "Kişi sayısı")]
    public int Kapasite { get; set; } = 4;

    // QR kodun içindeki rastgele anahtar. Masa numarası yerine bu kullanılır,
    // böylece kimse adres çubuğuna başka bir sayı yazarak başka masaya sipariş veremez.
    [StringLength(12)]
    [ValidateNever]
    public string Kod { get; set; } = string.Empty;

    // Giriş QR'ını okutan misafir bu masaya yerleştirildiyse dolu sayılır (sipariş vermeden de).
    public DateTime? OturmaZamani { get; set; }
    public int? KisiSayisi { get; set; }

    // Müşterinin "Garson çağır" veya "Hesabı iste" talebi.
    public string? CagriTuru { get; set; }
    public DateTime? CagriZamani { get; set; }

    public ICollection<Adisyon> Adisyonlar { get; set; } = new List<Adisyon>();
}

// Iptal: ödeme alınmadan kapanan hesap. Yalnızca iptal edilmiş siparişleri olan masa boşaltılınca
// adisyon silinmez bu durumla saklanır; iptaller gün sonu raporunda sayılmaya devam eder.
public enum AdisyonDurumu { Acik, Kapandi, Iptal }
public enum OdemeYontemi { Nakit, Kart }

// Bir masanın açılışından ödemesine kadar olan hesabı.
public class Adisyon
{
    public int Id { get; set; }

    public int MasaId { get; set; }
    public Masa? Masa { get; set; }

    public DateTime AcilisZamani { get; set; } = DateTime.Now;
    public DateTime? KapanisZamani { get; set; }
    public AdisyonDurumu Durum { get; set; } = AdisyonDurumu.Acik;

    public OdemeYontemi? OdemeYontemi { get; set; }
    public decimal? AlinanTutar { get; set; }
    public decimal? OdenenToplam { get; set; }

    [StringLength(100)]
    public string? KapatanPersonel { get; set; }

    // Hesap eşit bölündüyse kaç kişiye bölündüğü ve kaç payın ödendiği.
    public int? EsitBolumKisi { get; set; }
    public int EsitBolumOdenen { get; set; }

    public ICollection<Siparis> Siparisler { get; set; } = new List<Siparis>();
    public ICollection<Odeme> Odemeler { get; set; } = new List<Odeme>();

    // İptal edilen siparişler hesaba yazılmaz.
    [NotMapped]
    public decimal Toplam => Siparisler.Where(s => s.Durum != SiparisDurumu.Iptal).Sum(s => s.Toplam);

    [NotMapped]
    public decimal Odenen => Odemeler.Sum(o => o.Tutar);

    [NotMapped]
    public decimal Kalan => Math.Max(0, Toplam - Odenen);

    // Kampanyalarla kazanılan toplam indirim (fişte gösterilir).
    [NotMapped]
    public decimal Indirim => Siparisler.Where(s => s.Durum != SiparisDurumu.Iptal)
        .SelectMany(s => s.Kalemler).Sum(k => k.Indirim);
}

// Hesaptan alınan bir ödeme. Hesap bölündüyse bir adisyonun birden fazla ödemesi olur.
public class Odeme
{
    public int Id { get; set; }

    public int AdisyonId { get; set; }
    public Adisyon? Adisyon { get; set; }

    public DateTime Zaman { get; set; } = DateTime.Now;
    public decimal Tutar { get; set; }
    public OdemeYontemi Yontem { get; set; }

    // Nakitte müşteriden alınan para (para üstü için).
    public decimal? Alinan { get; set; }

    [StringLength(100)]
    public string? Personel { get; set; }

    // "Kalanın tamamı", "Ürün bazında", "Eşit pay 1/3"
    [StringLength(60)]
    public string Aciklama { get; set; } = string.Empty;

    public ICollection<OdemeKalemi> Kalemler { get; set; } = new List<OdemeKalemi>();
}

// Ürün bazında ödemede hangi kalemden kaç adet ödendiği (ara fiş için ad ve tutar kopyalanır).
public class OdemeKalemi
{
    public int Id { get; set; }

    public int OdemeId { get; set; }
    public Odeme? Odeme { get; set; }

    public int? SiparisKalemiId { get; set; }
    public SiparisKalemi? SiparisKalemi { get; set; }

    [StringLength(200)]
    public string UrunAdi { get; set; } = string.Empty;
    public int Adet { get; set; }
    public decimal Tutar { get; set; }
}

public enum SiparisDurumu { Yeni, Hazirlaniyor, Hazir, ServisEdildi, Iptal }
public enum SiparisKaynagi { Qr, Garson }

// Müşterinin tek seferde onayladığı sepet. Mutfağa tek bir fiş olarak düşer.
public class Siparis
{
    public int Id { get; set; }

    public int AdisyonId { get; set; }
    public Adisyon? Adisyon { get; set; }

    public DateTime Zaman { get; set; } = DateTime.Now;
    public SiparisDurumu Durum { get; set; } = SiparisDurumu.Yeni;
    public SiparisKaynagi Kaynak { get; set; } = SiparisKaynagi.Qr;

    [StringLength(200)]
    public string? Not { get; set; }

    // Giriş yapmış müşteri sipariş verdiyse "Siparişlerim" sayfasında görünsün diye.
    public string? MusteriId { get; set; }
    public Kullanici? Musteri { get; set; }

    [StringLength(100)]
    public string? HazirlayanSef { get; set; }
    public DateTime? BaslamaZamani { get; set; }
    public DateTime? HazirZamani { get; set; }

    public ICollection<SiparisKalemi> Kalemler { get; set; } = new List<SiparisKalemi>();

    [NotMapped]
    public decimal Toplam => Kalemler.Sum(k => k.BirimFiyat * k.Adet);
}

public class SiparisKalemi
{
    public int Id { get; set; }

    public int SiparisId { get; set; }
    public Siparis? Siparis { get; set; }

    // Ürün sonradan silinse veya fiyatı değişse bile eski adisyonlar bozulmasın diye
    // ad ve fiyat sipariş anında kopyalanır.
    public int? UrunId { get; set; }
    public Urun? Urun { get; set; }

    [StringLength(80)]
    public string UrunAdi { get; set; } = string.Empty;

    // Seçilen seçenekler ("Acılı, Ekstra kaşar") ya da paketin içeriği.
    [StringLength(250)]
    public string? Secenekler { get; set; }

    // Bu kaleme özel not ("Soğansız").
    [StringLength(120)]
    public string? Not { get; set; }

    // Ödenecek birim fiyat (seçenekler ve indirim dahil).
    public decimal BirimFiyat { get; set; }

    // Kampanya uygulandıysa indirimsiz birim fiyat ve kampanyanın adı.
    public decimal? ListeFiyati { get; set; }

    [StringLength(60)]
    public string? KampanyaAdi { get; set; }

    public int Adet { get; set; }

    // Hesap ürün bazında bölündüyse bu kalemden kaç adedin ödendiği.
    public int OdenenAdet { get; set; }

    [NotMapped]
    public decimal Tutar => BirimFiyat * Adet;

    [NotMapped]
    public decimal Indirim => ListeFiyati.HasValue ? (ListeFiyati.Value - BirimFiyat) * Adet : 0;
}

// Gün sonu (Z raporu). Garson günü kapatınca o ana kadarki kasa bu kayıtta dondurulur;
// sonraki gün sonu bu kaydın bitişinden başlar. Kayıt silinmez, Z numarası sırayla artar.
public class GunSonu
{
    public int Id { get; set; } // Z numarası

    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }

    [StringLength(100)]
    public string? Personel { get; set; }

    public int HesapSayisi { get; set; }
    public int OdemeSayisi { get; set; }
    public decimal NakitToplam { get; set; }
    public decimal KartToplam { get; set; }
    public decimal IndirimToplam { get; set; }
    public int IptalSayisi { get; set; }
    public decimal IptalTutari { get; set; }

    [NotMapped]
    public decimal Toplam => NakitToplam + KartToplam;
}
