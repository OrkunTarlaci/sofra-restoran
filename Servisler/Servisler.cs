using System.Globalization;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using QRCoder;
using RestoranSistemi.Hubs;
using RestoranSistemi.Models;

namespace RestoranSistemi.Servisler;

// Sipariş değişikliklerini mutfağa, salona ve ilgili masaya anında duyurur.
public class BildirimServisi
{
    private readonly IHubContext<SiparisHub> _hub;
    public BildirimServisi(IHubContext<SiparisHub> hub) => _hub = hub;

    // olay: yeni-siparis, hazir, servis, cagri, cagri-kapandi, misafir, hesap-kapandi...
    // Tarayıcı olaya göre ses çalar ve kısa bildirim gösterir.
    public Task DuyurAsync(string masaKodu, string olay, int? masaNo = null) =>
        _hub.Clients.Groups("mutfak", "salon", "karsilama", "masa-" + masaKodu).SendAsync("guncelle", olay, masaNo);
}

// Masa QR kodlarını üretir.
public class QrServisi
{
    private readonly IConfiguration _ayarlar;
    public QrServisi(IConfiguration ayarlar) => _ayarlar = ayarlar;

    public static string YeniKod() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();

    // QR içine yazılacak adres. Site yayına alınınca appsettings.json'daki "QrAdresi"
    // doldurulur. Boşsa ve sayfa localhost'tan açıldıysa, telefonların aynı Wi-Fi
    // üzerinden ulaşabilmesi için bilgisayarın yerel ağ IP'si kullanılır.
    public string TabanAdres(HttpRequest istek)
    {
        var ayar = _ayarlar["QrAdresi"];
        if (!string.IsNullOrWhiteSpace(ayar)) return ayar.TrimEnd('/');

        var host = istek.Host.Host;
        if (host is "localhost" or "127.0.0.1" or "[::1]")
        {
            var ip = YerelIp();
            if (ip != null) host = ip;
        }
        var port = istek.Host.Port is int p and not 80 and not 443 ? ":" + p : "";
        return $"{istek.Scheme}://{host}{port}";
    }

    public byte[] Png(string metin)
    {
        using var uretici = new QRCodeGenerator();
        using var veri = uretici.CreateQrCode(metin, QRCodeGenerator.ECCLevel.M);
        return new PngByteQRCode(veri).GetGraphic(12, new byte[] { 31, 29, 26 }, new byte[] { 255, 255, 255 });
    }

    private static string? YerelIp()
    {
        var adresler = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up
                        && n.NetworkInterfaceType != NetworkInterfaceType.Loopback
                        && !n.Description.Contains("Virtual", StringComparison.OrdinalIgnoreCase)
                        && !n.Description.Contains("VMware", StringComparison.OrdinalIgnoreCase))
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Select(a => a.Address)
            .Where(a => a.AddressFamily == AddressFamily.InterNetwork && !a.ToString().StartsWith("169.254"))
            .Select(a => a.ToString())
            .ToList();

        return adresler.FirstOrDefault(a => a.StartsWith("192.168.")) ?? adresler.FirstOrDefault();
    }
}

// Görünümlerde kullanılan biçimlendirme yardımcıları.
public static class Bicim
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static string Para(decimal tutar) => tutar.ToString("#,##0.00", Tr) + " ₺";

    public static string Saat(DateTime t) => t.ToString("HH:mm", Tr);

    public static string Tarih(DateTime t) => t.ToString("d MMMM yyyy, HH:mm", Tr);

    public static string Gecen(DateTime t)
    {
        var dk = (int)(DateTime.Now - t).TotalMinutes;
        if (dk < 1) return "az önce";
        if (dk < 60) return $"{dk} dk önce";
        return $"{dk / 60} sa {dk % 60} dk önce";
    }

    public static string Etiket(SiparisDurumu d) => d switch
    {
        SiparisDurumu.Yeni => "Sırada",
        SiparisDurumu.Hazirlaniyor => "Hazırlanıyor",
        SiparisDurumu.Hazir => "Servise hazır",
        SiparisDurumu.ServisEdildi => "Servis edildi",
        _ => "İptal"
    };

    public static string Sinif(SiparisDurumu d) => d.ToString().ToLowerInvariant();
}

// Identity hata mesajlarının Türkçesi (varsayılanlar İngilizce gelir).
public class TurkceIdentityHatalari : IdentityErrorDescriber
{
    public override IdentityError DuplicateEmail(string email) => new() { Code = nameof(DuplicateEmail), Description = $"{email} adresiyle zaten bir hesap var." };
    public override IdentityError DuplicateUserName(string userName) => new() { Code = nameof(DuplicateUserName), Description = $"{userName} adresiyle zaten bir hesap var." };
    public override IdentityError InvalidEmail(string? email) => new() { Code = nameof(InvalidEmail), Description = "E-posta adresi geçersiz." };
    public override IdentityError PasswordMismatch() => new() { Code = nameof(PasswordMismatch), Description = "Mevcut şifre yanlış." };
    public override IdentityError PasswordTooShort(int length) => new() { Code = nameof(PasswordTooShort), Description = $"Şifre en az {length} karakter olmalı." };
    public override IdentityError PasswordRequiresDigit() => new() { Code = nameof(PasswordRequiresDigit), Description = "Şifrede en az bir rakam olmalı." };
    public override IdentityError PasswordRequiresLower() => new() { Code = nameof(PasswordRequiresLower), Description = "Şifrede en az bir küçük harf olmalı." };
    public override IdentityError PasswordRequiresUpper() => new() { Code = nameof(PasswordRequiresUpper), Description = "Şifrede en az bir büyük harf olmalı." };
    public override IdentityError PasswordRequiresNonAlphanumeric() => new() { Code = nameof(PasswordRequiresNonAlphanumeric), Description = "Şifrede en az bir sembol olmalı." };
}
