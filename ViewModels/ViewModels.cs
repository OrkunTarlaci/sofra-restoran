using RestoranSistemi.Servisler;
using System.ComponentModel.DataAnnotations;
using RestoranSistemi.Models;

namespace RestoranSistemi.ViewModels;

// ---------- Hesap işlemleri ----------

public class KayitViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Sifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Şifre (tekrar)")]
    public string SifreTekrar { get; set; } = string.Empty;
}

public class GirisViewModel
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; } = true;

    public string? DonusUrl { get; set; }
}

public class SifreDegistirViewModel
{
    [Required(ErrorMessage = "Mevcut şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mevcut şifre")]
    public string MevcutSifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yeni şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni şifre")]
    public string YeniSifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(YeniSifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Yeni şifre (tekrar)")]
    public string YeniSifreTekrar { get; set; } = string.Empty;
}

// ---------- Müşteri (QR menü) ----------

public class MasaMenuViewModel
{
    public Masa Masa { get; set; } = null!;
    public List<Kategori> Kategoriler { get; set; } = new();
    public FiyatTablosu Fiyatlar { get; set; } = null!;
}

// Müşteri telefonundan JSON olarak gelen sepet.
public class SiparisIstegi
{
    public string Kod { get; set; } = string.Empty;
    public string? Not { get; set; }
    public List<SepetKalemi> Kalemler { get; set; } = new();
}

// Sepetteki bir satır: ya bir ürün (seçenekleri ve notuyla) ya da bir menü paketi.
public class SepetKalemi
{
    public int? UrunId { get; set; }
    public int? KampanyaId { get; set; }
    public int Adet { get; set; }
    public List<int>? Secenekler { get; set; }
    public string? Not { get; set; }
}

// ---------- Salon (garson) ----------

public class MasaDurumu
{
    public Masa Masa { get; set; } = null!;
    public Adisyon? Adisyon { get; set; }

    public bool Dolu => Adisyon != null || Masa.OturmaZamani != null;

    public int MutfaktaSayisi => Adisyon?.Siparisler.Count(s => s.Durum is SiparisDurumu.Yeni or SiparisDurumu.Hazirlaniyor) ?? 0;
    public int HazirSayisi => Adisyon?.Siparisler.Count(s => s.Durum == SiparisDurumu.Hazir) ?? 0;
}

public class SalonViewModel
{
    public List<MasaDurumu> Masalar { get; set; } = new();
    public List<Siparis> ServiseHazir { get; set; } = new();
    public decimal BugunkuCiro { get; set; }
    public int BugunKapananAdisyon { get; set; }
}

public class AdisyonDetayViewModel
{
    public Masa Masa { get; set; } = null!;
    public Adisyon? Adisyon { get; set; }
    public List<Kategori> Menu { get; set; } = new();
    public FiyatTablosu Fiyatlar { get; set; } = null!;

    // Taşıma listesi: diğer masalar ve dolu olup olmadıkları (dolu masaya taşımak hesapları birleştirir).
    public List<(Masa Masa, bool Dolu)> DigerMasalar { get; set; } = new();
}

public class GecmisViewModel
{
    public DateTime Gun { get; set; }
    public List<Adisyon> Adisyonlar { get; set; } = new();
    // Bölünmüş hesapta bir kişi kartla, diğeri nakit ödeyebilir; kasa ödemeler üzerinden sayılır.
    public decimal NakitToplam => Adisyonlar.SelectMany(a => a.Odemeler).Where(o => o.Yontem == OdemeYontemi.Nakit).Sum(o => o.Tutar);
    public decimal KartToplam => Adisyonlar.SelectMany(a => a.Odemeler).Where(o => o.Yontem == OdemeYontemi.Kart).Sum(o => o.Tutar);
    public decimal IndirimToplam => Adisyonlar.Sum(a => a.Indirim);

    // O günün en çok satan 5 ürünü (iptal edilen siparişler sayılmaz).
    public List<(string Ad, int Adet, decimal Tutar)> EnCokSatanlar => Adisyonlar
        .SelectMany(a => a.Siparisler.Where(s => s.Durum != SiparisDurumu.Iptal))
        .SelectMany(s => s.Kalemler)
        .GroupBy(k => k.UrunAdi)
        .Select(g => (g.Key, g.Sum(k => k.Adet), g.Sum(k => k.Adet * k.BirimFiyat)))
        .OrderByDescending(x => x.Item2).ThenByDescending(x => x.Item3)
        .Take(5).ToList();
}

// ---------- Kampanya formu ----------

public class KampanyaFormuViewModel
{
    public Kampanya Kampanya { get; set; } = null!;
    // Ürün Id -> adet (0 ya da yoksa kampanyada değil).
    public Dictionary<int, int> Adetler { get; set; } = new();
    public List<Kategori> Kategoriler { get; set; } = new();
}

// ---------- Mutfak ----------

public class MutfakViewModel
{
    public List<Siparis> Yeni { get; set; } = new();
    public List<Siparis> Hazirlaniyor { get; set; } = new();
    public List<Siparis> Hazir { get; set; } = new();
}

public class GorselKaynagi
{
    public int UrunId { get; set; }
    public string Dosya { get; set; } = "";
    public string Baslik { get; set; } = "";
    public string Yazar { get; set; } = "";
    public string Lisans { get; set; } = "";
    public string LisansUrl { get; set; } = "";
    public string Sayfa { get; set; } = "";
}

// Karşılama ekranı ve ana sayfa sayacı için boş/toplam masa sayısı.
public record MasaDurumOzeti(int Bos, int Toplam);

// Masa QR ızgarasındaki bir kutu: masa ve şu an dolu olup olmadığı.
public record MasaQrOgesi(Masa Masa, bool Dolu);
