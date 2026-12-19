using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RestoranSistemi.Models;

namespace RestoranSistemi.Data;

// IdentityDbContext, Identity tablolarını (AspNetUsers, AspNetRoles...) da oluşturur.
public class UygulamaDbContext : IdentityDbContext<Kullanici>
{
    public UygulamaDbContext(DbContextOptions<UygulamaDbContext> options) : base(options) { }

    public DbSet<Kategori> Kategoriler => Set<Kategori>();
    public DbSet<Urun> Urunler => Set<Urun>();
    public DbSet<Masa> Masalar => Set<Masa>();
    public DbSet<Adisyon> Adisyonlar => Set<Adisyon>();
    public DbSet<Siparis> Siparisler => Set<Siparis>();
    public DbSet<SiparisKalemi> SiparisKalemleri => Set<SiparisKalemi>();
    public DbSet<UrunSecenegi> UrunSecenekleri => Set<UrunSecenegi>();
    public DbSet<Kampanya> Kampanyalar => Set<Kampanya>();
    public DbSet<KampanyaUrunu> KampanyaUrunleri => Set<KampanyaUrunu>();
    public DbSet<Odeme> Odemeler => Set<Odeme>();
    public DbSet<OdemeKalemi> OdemeKalemleri => Set<OdemeKalemi>();
    public DbSet<GunSonu> GunSonlari => Set<GunSonu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Ürünü olan kategori silinemez.
        builder.Entity<Urun>().HasOne(u => u.Kategori).WithMany(k => k.Urunler)
            .HasForeignKey(u => u.KategoriId).OnDelete(DeleteBehavior.Restrict);

        // Aynı numarada iki masa, aynı QR anahtarına sahip iki masa olamaz.
        builder.Entity<Masa>().HasIndex(m => m.No).IsUnique();
        builder.Entity<Masa>().HasIndex(m => m.Kod).IsUnique();

        // Geçmiş adisyonu olan masa silinemez (ciro kayıtları kaybolmasın).
        builder.Entity<Adisyon>().HasOne(a => a.Masa).WithMany(m => m.Adisyonlar)
            .HasForeignKey(a => a.MasaId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Siparis>().HasOne(s => s.Adisyon).WithMany(a => a.Siparisler)
            .HasForeignKey(s => s.AdisyonId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<Siparis>().HasOne(s => s.Musteri).WithMany()
            .HasForeignKey(s => s.MusteriId).OnDelete(DeleteBehavior.SetNull);

        builder.Entity<SiparisKalemi>().HasOne(k => k.Siparis).WithMany(s => s.Kalemler)
            .HasForeignKey(k => k.SiparisId).OnDelete(DeleteBehavior.Cascade);
        // Ürün silinirse kalem kalır, sadece bağlantısı kopar (ad ve fiyat kalemde saklı).
        builder.Entity<SiparisKalemi>().HasOne(k => k.Urun).WithMany()
            .HasForeignKey(k => k.UrunId).OnDelete(DeleteBehavior.SetNull);

        // Ürün silinince seçenekleri ve kampanyadaki yeri de silinir.
        builder.Entity<UrunSecenegi>().HasOne(s => s.Urun).WithMany(u => u.Secenekler)
            .HasForeignKey(s => s.UrunId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<KampanyaUrunu>().HasOne(k => k.Kampanya).WithMany(k => k.Urunler)
            .HasForeignKey(k => k.KampanyaId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<KampanyaUrunu>().HasOne(k => k.Urun).WithMany()
            .HasForeignKey(k => k.UrunId).OnDelete(DeleteBehavior.Cascade);

        // Ödemeler adisyona bağlıdır; ödeme kalemi, sipariş kalemi silinse de ara fişte kalsın.
        builder.Entity<Odeme>().HasOne(o => o.Adisyon).WithMany(a => a.Odemeler)
            .HasForeignKey(o => o.AdisyonId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<OdemeKalemi>().HasOne(k => k.Odeme).WithMany(o => o.Kalemler)
            .HasForeignKey(k => k.OdemeId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<OdemeKalemi>().HasOne(k => k.SiparisKalemi).WithMany()
            .HasForeignKey(k => k.SiparisKalemiId).OnDelete(DeleteBehavior.SetNull);

        // Enum'lar veritabanında okunabilir olsun diye metin olarak saklanır.
        builder.Entity<Siparis>().Property(s => s.Durum).HasConversion<string>().HasMaxLength(20);
        builder.Entity<Siparis>().Property(s => s.Kaynak).HasConversion<string>().HasMaxLength(10);
        builder.Entity<Adisyon>().Property(a => a.Durum).HasConversion<string>().HasMaxLength(10);
        builder.Entity<Adisyon>().Property(a => a.OdemeYontemi).HasConversion<string>().HasMaxLength(10);
        builder.Entity<Odeme>().Property(o => o.Yontem).HasConversion<string>().HasMaxLength(10);
        builder.Entity<Kampanya>().Property(k => k.Tur).HasConversion<string>().HasMaxLength(20);

        BaslangicVerileri(builder);
    }

    // Migration ile veritabanına yazılan başlangıç menüsü ve masalar.
    private static void BaslangicVerileri(ModelBuilder builder)
    {
        builder.Entity<Kategori>().HasData(
            new Kategori { Id = 1, Ad = "Çorbalar", Sira = 1 },
            new Kategori { Id = 2, Ad = "Başlangıçlar", Sira = 2 },
            new Kategori { Id = 3, Ad = "Ana yemekler", Sira = 3 },
            new Kategori { Id = 4, Ad = "Pideler", Sira = 4 },
            new Kategori { Id = 5, Ad = "Tatlılar", Sira = 5 },
            new Kategori { Id = 6, Ad = "İçecekler", Sira = 6 });

        var urunler = new[]
        {
            new Urun { Id = 1, KategoriId = 1, Ad = "Mercimek çorbası", Aciklama = "Limon ve kıtır ekmekle", Fiyat = 120, HazirlamaSuresiDk = 5 },
            new Urun { Id = 2, KategoriId = 1, Ad = "Ezogelin çorbası", Aciklama = "Bulgur, kırmızı mercimek, nane", Fiyat = 120, HazirlamaSuresiDk = 5 },
            new Urun { Id = 3, KategoriId = 1, Ad = "Yayla çorbası", Aciklama = "Yoğurtlu, pirinçli", Fiyat = 130, HazirlamaSuresiDk = 5 },
            new Urun { Id = 4, KategoriId = 2, Ad = "Humus", Aciklama = "Tahin, zeytinyağı, pul biber", Fiyat = 140, HazirlamaSuresiDk = 5 },
            new Urun { Id = 5, KategoriId = 2, Ad = "Haydari", Aciklama = "Süzme yoğurt, dereotu, sarımsak", Fiyat = 120, HazirlamaSuresiDk = 5 },
            new Urun { Id = 6, KategoriId = 2, Ad = "Sigara böreği", Aciklama = "4 adet, beyaz peynirli", Fiyat = 150, HazirlamaSuresiDk = 10 },
            new Urun { Id = 7, KategoriId = 3, Ad = "Adana kebap", Aciklama = "Közlenmiş biber ve domatesle", Fiyat = 420, HazirlamaSuresiDk = 20 },
            new Urun { Id = 8, KategoriId = 3, Ad = "Tavuk şiş", Aciklama = "Pilav ve salata ile", Fiyat = 340, HazirlamaSuresiDk = 18 },
            new Urun { Id = 9, KategoriId = 3, Ad = "İskender", Aciklama = "Tereyağı, domates sos, yoğurt", Fiyat = 460, HazirlamaSuresiDk = 15 },
            new Urun { Id = 10, KategoriId = 3, Ad = "Izgara köfte", Aciklama = "Piyaz eşliğinde", Fiyat = 360, HazirlamaSuresiDk = 15 },
            new Urun { Id = 11, KategoriId = 3, Ad = "Karnıyarık", Aciklama = "Pilav ile", Fiyat = 300, HazirlamaSuresiDk = 10 },
            new Urun { Id = 12, KategoriId = 4, Ad = "Kıymalı pide", Fiyat = 280, HazirlamaSuresiDk = 15 },
            new Urun { Id = 13, KategoriId = 4, Ad = "Kaşarlı pide", Fiyat = 250, HazirlamaSuresiDk = 15 },
            new Urun { Id = 14, KategoriId = 4, Ad = "Kuşbaşılı pide", Fiyat = 320, HazirlamaSuresiDk = 18 },
            new Urun { Id = 15, KategoriId = 5, Ad = "Künefe", Aciklama = "Antep fıstıklı, sıcak servis", Fiyat = 220, HazirlamaSuresiDk = 12 },
            new Urun { Id = 16, KategoriId = 5, Ad = "Fırın sütlaç", Fiyat = 140, HazirlamaSuresiDk = 2 },
            new Urun { Id = 17, KategoriId = 5, Ad = "Fıstıklı baklava", Aciklama = "4 dilim", Fiyat = 260, HazirlamaSuresiDk = 2 },
            new Urun { Id = 18, KategoriId = 6, Ad = "Ayran", Fiyat = 50, HazirlamaSuresiDk = 1 },
            new Urun { Id = 19, KategoriId = 6, Ad = "Çay", Fiyat = 30, HazirlamaSuresiDk = 2 },
            new Urun { Id = 20, KategoriId = 6, Ad = "Türk kahvesi", Fiyat = 80, HazirlamaSuresiDk = 5 },
            new Urun { Id = 21, KategoriId = 6, Ad = "Kola", Aciklama = "33 cl, buzlu ve limonlu", Fiyat = 70, HazirlamaSuresiDk = 1 },
            new Urun { Id = 22, KategoriId = 6, Ad = "Su", Aciklama = "50 cl", Fiyat = 25, HazirlamaSuresiDk = 1 }
        };
        // Menü fotoğrafları wwwroot/img/menu klasöründe (kaynakları: /Home/Gorseller).
        foreach (var u in urunler) u.GorselYolu = $"/img/menu/urun-{u.Id}.jpg";
        builder.Entity<Urun>().HasData(urunler);

        // Ürün seçenekleri. Grubu olanlardan biri seçilir, grubu boş olanlar isteğe bağlı eklemedir.
        var secenek = 0;
        UrunSecenegi S(int urun, string? grup, string ad, decimal ek = 0) =>
            new() { Id = ++secenek, UrunId = urun, Grup = grup, Ad = ad, EkFiyat = ek, Sira = secenek };
        builder.Entity<UrunSecenegi>().HasData(
            S(7, "Acı", "Acılı"), S(7, "Acı", "Acısız"), S(7, null, "Soğansız"), S(7, null, "Ekstra közlenmiş biber", 25),
            S(8, "Yanında", "Pilav"), S(8, "Yanında", "Patates kızartması", 20), S(8, null, "Acılı sos"),
            S(9, null, "Yoğurtsuz"), S(9, null, "Ekstra tereyağı", 30),
            S(10, "Pişme", "Az pişmiş"), S(10, "Pişme", "Orta pişmiş"), S(10, "Pişme", "İyi pişmiş"), S(10, null, "Soğansız"), S(10, null, "Ekstra köfte (4 adet)", 120),
            S(12, null, "Soğansız"), S(12, null, "Yumurtalı", 20),
            S(13, null, "Yumurtalı", 20), S(13, null, "Ekstra kaşar", 35),
            S(14, null, "Ekstra kaşar", 35),
            S(15, null, "Dondurmalı", 40),
            S(19, "Demi", "Normal"), S(19, "Demi", "Açık"), S(19, "Demi", "Koyu"),
            S(20, "Şeker", "Sade"), S(20, "Şeker", "Az şekerli"), S(20, "Şeker", "Orta"), S(20, "Şeker", "Şekerli"),
            S(21, "Buz", "Buzlu"), S(21, "Buz", "Buzsuz")
        );

        builder.Entity<Kampanya>().HasData(
            new Kampanya { Id = 1, Ad = "Öğle menüsü", Aciklama = "Adana kebap, ayran ve fırın sütlaç", Tur = KampanyaTuru.MenuPaketi, PaketFiyati = 520, BaslangicSaati = new TimeOnly(11, 30), BitisSaati = new TimeOnly(15, 0) },
            new Kampanya { Id = 2, Ad = "İkindi çayı", Aciklama = "Çay, kahve ve tatlılarda %25 indirim", Tur = KampanyaTuru.UrunIndirimi, IndirimYuzde = 25, BaslangicSaati = new TimeOnly(15, 0), BitisSaati = new TimeOnly(18, 0) },
            new Kampanya { Id = 3, Ad = "Pide şenliği", Aciklama = "Bütün pidelerde %15 indirim", Tur = KampanyaTuru.UrunIndirimi, IndirimYuzde = 15 },
            new Kampanya { Id = 4, Ad = "Aile paketi", Aciklama = "2 kıymalı, 1 kaşarlı pide ve 4 ayran", Tur = KampanyaTuru.MenuPaketi, PaketFiyati = 850 }
        );
        builder.Entity<KampanyaUrunu>().HasData(
            new KampanyaUrunu { Id = 1, KampanyaId = 1, UrunId = 7, Adet = 1 },
            new KampanyaUrunu { Id = 2, KampanyaId = 1, UrunId = 18, Adet = 1 },
            new KampanyaUrunu { Id = 3, KampanyaId = 1, UrunId = 16, Adet = 1 },
            new KampanyaUrunu { Id = 4, KampanyaId = 2, UrunId = 19, Adet = 1 },
            new KampanyaUrunu { Id = 5, KampanyaId = 2, UrunId = 20, Adet = 1 },
            new KampanyaUrunu { Id = 6, KampanyaId = 2, UrunId = 15, Adet = 1 },
            new KampanyaUrunu { Id = 7, KampanyaId = 2, UrunId = 17, Adet = 1 },
            new KampanyaUrunu { Id = 8, KampanyaId = 3, UrunId = 12, Adet = 1 },
            new KampanyaUrunu { Id = 9, KampanyaId = 3, UrunId = 13, Adet = 1 },
            new KampanyaUrunu { Id = 10, KampanyaId = 3, UrunId = 14, Adet = 1 },
            new KampanyaUrunu { Id = 11, KampanyaId = 4, UrunId = 12, Adet = 2 },
            new KampanyaUrunu { Id = 12, KampanyaId = 4, UrunId = 13, Adet = 1 },
            new KampanyaUrunu { Id = 13, KampanyaId = 4, UrunId = 18, Adet = 4 }
        );

        // HasData sabit değer ister; bu yüzden QR anahtarları burada elle yazıldı.
        // Yeni eklenen masalar için anahtar rastgele üretilir.
        string[] kodlar = { "k7q2m9xa", "p3w8n1zt", "h6d4r2vb", "m9c5t7ke", "x2f8j4ls", "b5n1q6wp", "t8g3y9dm", "r4k7v2hc" };
        int[] kapasiteler = { 4, 4, 6, 2, 4, 8, 4, 6 };
        builder.Entity<Masa>().HasData(Enumerable.Range(1, 8).Select(i => new Masa
        {
            Id = i,
            No = i,
            Bolge = i <= 6 ? "Salon" : "Bahçe",
            Kapasite = kapasiteler[i - 1],
            Kod = kodlar[i - 1]
        }));
    }
}
