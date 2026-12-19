using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RestoranSistemi.Data;
using RestoranSistemi.Hubs;
using RestoranSistemi.Models;
using RestoranSistemi.Servisler;

var builder = WebApplication.CreateBuilder(args);

// Formlardan gelen ondalık sayılar (ör. fiyat 120.50) her bilgisayarda aynı okunsun diye
// sabit kültür kullanılır. Ekranda para ve tarih Türkçe biçimde Bicim sınıfıyla yazılır.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

// 1) SQLite veritabanı bağlantısı (appsettings.json -> ConnectionStrings)
builder.Services.AddDbContext<UygulamaDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("VarsayilanBaglanti")));

// 2) EF Core Identity: kullanıcı ve rol yönetimi
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
{
    options.Password.RequiredLength = 6;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<UygulamaDbContext>()
.AddErrorDescriber<TurkceIdentityHatalari>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    options.ExpireTimeSpan = TimeSpan.FromHours(12); // bir vardiya boyunca oturum açık kalsın
    options.SlidingExpiration = true;
});

builder.Services.AddControllersWithViews(options =>
{
    var m = options.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    m.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' geçerli bir değer değil.");
    m.SetValueMustBeANumberAccessor(alan => "Bir sayı girin.");
    m.SetMissingBindRequiredValueAccessor(alan => "Bu alan zorunludur.");
});

// 3) Anlık bildirim (mutfak, salon, masa ekranları) ve yardımcı servisler
builder.Services.AddSignalR();
builder.Services.AddScoped<BildirimServisi>();
builder.Services.AddScoped<KampanyaServisi>();
builder.Services.AddScoped<SiparisServisi>();
builder.Services.AddSingleton<QrServisi>();
builder.Services.AddSingleton<MasaYonlendirici>();
builder.Services.AddScoped<GunSonuServisi>();

// Müşteri sepeti JSON ile gönderildiği için antiforgery anahtarı başlıkta da kabul edilir.
builder.Services.AddAntiforgery(o => o.HeaderName = "RequestVerificationToken");

// Site bir barındırma servisinin arkasında (https -> uygulama) çalışınca gerçek adresi ve
// https olduğunu vekil sunucunun başlıklarından öğren: QR kodlar doğru adrese (https) yönlensin.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear();
});

// Türkçe karakterler sayfa kaynağında (ş, ğ, ı...) olduğu gibi yazılsın.
builder.Services.AddSingleton(HtmlEncoder.Create(UnicodeRanges.All));

var app = builder.Build();
app.UseForwardedHeaders();

// Migration'ları uygula, rolleri ve personel hesaplarını oluştur.
await VeriTohumlayici.CalistirAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Not: HTTPS yönlendirmesi kapalı. Telefonlar aynı Wi-Fi'dan http://<bilgisayar-ip>:5080
// adresiyle bağlandığında sertifika uyarısı çıkmasın diye. Yayına alınınca açılabilir.
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// QR kodun açtığı kısa adres: /m/{masa-kodu}
app.MapControllerRoute(name: "masa", pattern: "m/{kod}", defaults: new { controller = "Masa", action = "Index" });
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapHub<SiparisHub>("/hub/siparis");

app.Run();
