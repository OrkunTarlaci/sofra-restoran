# Sofra · Restoran sipariş ve adisyon sistemi

İnternet Programcılığı final projesi. ASP.NET Core MVC 9, Entity Framework Core 9.0.2, SQLite ve EF Core Identity 9.0.2 ile yazıldı.

Her masanın kendine ait, değişmeyen bir QR kodu var. Misafir oturduğu masadaki QR'ı okutunca o masanın menüsü telefonda açılır ve masa garson ekranında dolu görünür; aynı masadaki arkadaşları da aynı QR'ı okutup aynı hesaba sipariş verir. Ana sayfadaki boş/dolu yazıları canlı değişir. Müşteri fotoğraflı menüden sepetini doldurup onaylar. Sipariş o anda şeflerin ekranına düşer. Şef "Hazır" deyince garsonun salon ekranında görünür; garson tabağı götürür, hesabı nakit ya da kartla (POS benzetimi) kapatır ve fiş çıkarır. Ekranlar SignalR ile birbirini anında günceller, sayfa yenilemek gerekmez.

## Çalıştırma

```powershell
dotnet run
```

Tarayıcıda `http://localhost:5080` açılır. Veritabanı (`restoran.db`) ilk çalıştırmada migration ile kendiliğinden oluşur; menü, 8 masa, kampanyalar ve personel hesapları hazır gelir.

VS Code'da: klasörü açın, `Ctrl+Shift+B` ile "Çalıştır" görevini başlatın (ya da C# Dev Kit kuruluysa F5).

### Telefondan bağlanmak

Uygulama `0.0.0.0:5080` adresini dinler, yani aynı Wi-Fi ağındaki telefonlar bilgisayara bağlanabilir. "Masalar ve QR > QR kartlarını yazdır" sayfasındaki kodlar bilgisayarın yerel IP'sine (ör. `http://192.168.1.22:5080`) yönlenir. Telefon bağlanamıyorsa Windows Güvenlik Duvarı ilk açılışta sorduğunda "Özel ağlar" için izin verin.

### İnternette yayınlamak

[![Render'a yükle](https://render.com/images/deploy-to-render-button.svg)](https://render.com/deploy?repo=https://github.com/OrkunTarlaci/sofra-restoran)

Depoda bir `Dockerfile` ve Render için `render.yaml` var. Render'da (ücretsiz plan) **New > Blueprint** seçilip bu GitHub deposu bağlanınca site kendiliğinden derlenir ve `https://<servis-adı>.onrender.com` adresinde açılır. Her yeni commit'te site yeniden kurulur.

- QR kodlar sitenin kendi adresine (https) yönlenir; barındırma servisinin vekil başlıkları okunur. Farklı bir alan adı kullanılacaksa `QrAdresi` ayarı (ya da `QrAdresi` ortam değişkeni) o adrese ayarlanır.
- Ücretsiz planda kalıcı disk yoktur ve servis 15 dakika boş kalınca uyur. Uyandığında ya da yeniden kurulduğunda veritabanı örnek verilerle sıfırdan oluşur; sunum için bu bir avantajdır. İlk açılış 30-60 saniye sürebilir.
- Aynı `Dockerfile` Railway, Fly.io ya da Azure gibi Docker çalıştıran her serviste kullanılabilir. Uygulama portu `PORT` değişkeninden alır.

Ana sayfada üç büyük kutu var: kırmızı kutu menü ve sipariş (8 masanın QR'ı burada), mavi kutu garson girişi, yeşil kutu şef girişi. Yazılar ve düğmeler büyük tutuldu; her ekranda yapılacak iş bir iki dokunuşla biter.

## Öne çıkanlar

- **Masa QR'ları:** `Controllers/MasaController.cs` (`OturtAsync`, `Qr`), `Views/Shared/_MasaQrlari.cshtml`. QR'da masa numarası yerine masanın gizli kodu (`/m/k7q2m9xa`) bulunur. Boş masanın QR'ını okutan telefon masayı doldurur ve garsona "misafir geldi" uyarısı gider. Telefon bir çerezle o oturuşa bağlanır: hesap kapanıp masa boşaldıktan sonra eski telefon sayfayı yenilerse masa yeniden dolmaz. Garson ya da şef menüyü kendi ekranından açarsa masa dolmaz. QR'lar ana sayfada, garsonun salon ekranında, her masanın kendi ekranında ve yazdırılacak kartlar sayfasında aynıdır. Küçük QR'a dokununca tam ekran büyür (garson tableti misafire uzatabilir); "Menüyü bu cihazda aç" düğmesi telefonsuz denemek içindir.
- **Sesli uyarı:** Müşteri garson çağırınca ya da hesap isteyince garson ekranında zil çalar, şef "Hazır" deyince farklı bir ses çalar, mutfağa yeni sipariş gelince şefin ekranında iki kez çalan bir zil çalar, "Masa 4 yeni sipariş verdi" yazar ve yeni fiş yanıp söner. Başlanmamış sipariş beklerken mutfakta dakikada bir hatırlatma zili çalar; şef "Hazırlamaya başla"ya basınca susar. Ses bir kez açılınca açık kalır. Tarayıcılar her sayfa açılışında sesi ilk dokunuşa kadar kilitlediği için ses, ekranın herhangi bir yerine ilk dokunuşta sessizce açılır. Bir uyarı bu kilide takılırsa üstte şerit çıkar, dokununca kaçan ses çalar. Sekme başlığında bekleyen iş sayısı görünür.
- **Menü fotoğrafları:** `wwwroot/img/menu/`. Şef ürün düzenlerken kendi fotoğrafını yükleyebilir (JPG, PNG, WEBP; en fazla 4 MB). Dosyanın gerçekten resim olup olmadığı ilk baytlarından kontrol edilir, adı sunucuda rastgele verilir.
- **Toplu masa boşaltma:** Salon ekranında, QR okutup sipariş vermeden kalkan misafirlerin masalarını tek düğmeyle boşaltır. Siparişi olan masalara dokunmaz. Demoyu tekrar başlatmak için de kullanılır.
- **İndirim ve kampanyalar:** `Controllers/KampanyalarController.cs`, `Servisler/KampanyaServisi.cs`. Şef iki tür kampanya tanımlar: seçilen ürünlerde yüzde indirim ya da birkaç ürünü tek fiyata veren menü paketi. Saat aralığı verilirse (ör. 15:00–18:00) kampanya yalnızca o saatlerde geçerlidir; gece yarısını geçen aralık da olur. Müşteri menüsünün başında kampanyalar listelenir, indirimli üründe eski fiyat üstü çizili görünür. Fiyat her zaman sunucuda, sipariş anındaki saate göre hesaplanır; çakışan indirimlerden müşteri lehine olanı uygulanır. İndirim ekstra seçeneklere uygulanmaz. Örnek veride öğle menüsü (11:30–15:00), ikindi çayı %25 (15:00–18:00), pidelerde %15 ve aile paketi var.
- **Sipariş özelleştirme:** Ürünlere seçenek tanımlanır (`UrunSecenegi`). Aynı gruptakilerden biri seçilir (Pişme: Az / Orta / İyi), grubu olmayanlar isteğe bağlı eklemedir (Ekstra kaşar +35 ₺). Müşteri seçenekli ürüne dokununca seçim penceresi açılır; her sepet satırına ayrıca "soğansız" gibi not yazılabilir. Aynı ürün farklı seçenek ya da notla sepette ayrı satır olur. Seçenekler ve notlar mutfak fişinde, garson adisyonunda ve fişte görünür. Şef seçenekleri ürün düzenleme sayfasından ekler ve kaldırır.
- **Masa taşıma ve birleştirme:** Garson masa ekranından misafirleri başka masaya alır. Hedef masa boşsa adisyon olduğu gibi taşınır, doluysa iki hesap tek adisyonda birleşir (alınmış ödemeler dahil). Müşterinin telefonu eski masanın sayfasındaysa sayfa kendiliğinden yeni masaya geçer (`Servisler/MasaYonlendirici.cs`).
- **Hesap bölme:** Ödeme ekranında üç yol var: tek seferde, herkes kendi (ürün ve adet seçerek) ve eşit bölüşüm (kişi sayısına göre, kuruş farkı son kişiye kalır). Her kişi ayrı yöntemle (nakit/kart) öder ve ara fiş alır; kalan sıfırlanınca hesap kapanır, son fişte bütün ödemeler listelenir. Ödemesi alınmış ürün adisyondan çıkarılamaz, şef de o siparişi iptal edemez.
- **Gün sonu ve Z raporu:** `Controllers/GunSonuController.cs`, `Servisler/GunSonuServisi.cs`. Garson menüsündeki "Gün sonu" sayfası açık dönemin kasasını gösterir. X raporu günü kapatmadan ara durumu yazdırır. "Gün sonunu al" Z raporunu kaydeder (`GunSonu` tablosu, sıra numaralı) ve 80 mm fiş olarak yazdırır: hesap ve ödeme sayısı, ortalama hesap, nakit/kart, KDV dökümü (%10 dahil), kampanya indirimi, iptaller, personel bazında tahsilat ve ürün satışları. Açık hesap varken gün kapanmaz; masalar listelenir. Siparişleri iptal edilmiş bir masa boşaltılınca hesap silinmez, "İptal" durumuyla kapanır; böylece iptaller raporda sayılmaya devam eder. Sonraki dönem son Z raporunun bitişinden başlar, eski Z raporları her zaman yeniden açılıp yazdırılabilir.
- **Kasa raporu:** Günlük nakit/kart toplamları (bölünmüş hesaplarda her ödeme kendi yöntemine yazılır), kampanya indirimi toplamı ve günün en çok satan 5 ürünü.

## Hesaplar

| Rol | E-posta | Şifre | Ekran |
|---|---|---|---|
| Şef | sefomer@gmail.com | omer1234 | Mutfak, Menü, Kategoriler, Kampanyalar |
| Şef | sefemir@gmail.com | emir1234 | Mutfak, Menü, Kategoriler, Kampanyalar |
| Garson | garsonbekircan@gmail.com | bekircan1234 | Salon, Kasa ve geçmiş, Gün sonu, Masalar ve QR |

Müşteriler masa menüsünün sağ üstündeki "Hesap aç" bağlantısıyla (ya da giriş sayfasındaki "Kayıt olun") hesap açar; kayıttan sonra aynı masanın menüsüne dönerler. Sipariş vermek için hesap gerekmez; giriş yapan müşterinin siparişleri "Siparişlerim" sayfasında saklanır.

## Yönergedeki maddeler nerede?

| Madde | Karşılığı |
|---|---|
| EF Core + SQLite | `Data/UygulamaDbContext.cs`, bağlantı `appsettings.json` |
| Migration | `Migrations/` klasörü, açılışta `Database.MigrateAsync()` (`Data/VeriTohumlayici.cs`) |
| Identity: kayıt, giriş, çıkış, şifre değiştirme | `Controllers/HesapController.cs`, `Views/Hesap/` |
| Ekleme, listeleme, güncelleme, silme | Ürünler (`UrunlerController`), Kategoriler, Masalar, Kampanyalar (`KampanyalarController`), ürün seçenekleri; ayrıca sipariş, adisyon ve ödeme işlemleri |
| Rol bazlı yetki | `[Authorize(Roles = Roller.Sef)]`, `[Authorize(Roles = Roller.Garson)]` |
| Dosya yükleme | Ürün fotoğrafı (`UrunlerController.GorseliKaydetAsync`) |
| Responsive arayüz | Bootstrap 5 ızgarası + `wwwroot/css/site.css`; müşteri menüsü telefon için tasarlandı |

## Klasörler

```
Controllers/   Home, Hesap, Masa (müşteri QR menüsü), Mutfak, Salon (garson), Urunler, Kategoriler, Masalar
Data/          DbContext ve başlangıç verileri
Hubs/          SiparisHub: mutfak, salon ve masa ekranlarına anlık bildirim
Models/        Kategori, Urun, Masa, Adisyon, Siparis, SiparisKalemi, Kullanici
Servisler/     SiparisServisi (sipariş kuralları), BildirimServisi, QrServisi, Bicim
ViewModels/    Formlar ve ekran modelleri
Views/         Razor sayfaları
wwwroot/       site.css, site.js (canlı yenileme), masa.js (sepet)
```

## Tasarım kararları

- Sipariş fiyatı tarayıcıdan alınmaz, sunucu veritabanından okur. Sepette fiyatı değiştiren biri bir şey kazanmaz.
- QR kodda masa numarası değil rastgele bir anahtar (`/m/k7q2m9xa`) bulunur. Adres çubuğuna başka sayı yazarak başka masaya sipariş verilemez. Kart kaybolursa "Kodu yenile" eskisini geçersiz yapar.
- Sipariş kaleminde ürün adı ve fiyatı kopyalanır. Ürün silinse ya da zamlansa bile eski fişler değişmez.
- Geçmiş hesabı olan masa ve ürünü olan kategori silinemez.
- Mutfakta hazırlanan sipariş varken hesap kapatılamaz.
- Ödeme ekranı bir POS cihazı benzetimidir; kart bilgisi istenmez, saklanmaz.

## Fotoğraflar

Menü fotoğrafları Wikimedia Commons'tan, Creative Commons lisanslarıyla alındı ve 4:3 oranında kırpıldı. Yazar ve lisans listesi uygulamada "Fotoğraf kaynakları" sayfasında (sayfanın altındaki bağlantı) ve `wwwroot/img/menu/kaynaklar.json` dosyasında.
