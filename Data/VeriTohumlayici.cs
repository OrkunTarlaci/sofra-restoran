using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RestoranSistemi.Models;

namespace RestoranSistemi.Data;

// Uygulama açılırken bekleyen migration'ları uygular, rolleri ve personel hesaplarını oluşturur.
public static class VeriTohumlayici
{
    private record Personel(string Email, string AdSoyad, string Sifre, string Rol);

    private static readonly Personel[] PersonelListesi =
    {
        new("sefomer@gmail.com", "Şef Ömer", "omer1234", Roller.Sef),
        new("sefemir@gmail.com", "Şef Emir", "emir1234", Roller.Sef),
        new("garsonbekircan@gmail.com", "Bekircan", "bekircan1234", Roller.Garson),
    };

    public static async Task CalistirAsync(IServiceProvider servisler)
    {
        using var scope = servisler.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UygulamaDbContext>();
        await db.Database.MigrateAsync();

        var rolYoneticisi = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYoneticisi = scope.ServiceProvider.GetRequiredService<UserManager<Kullanici>>();

        foreach (var rol in new[] { Roller.Sef, Roller.Garson, Roller.Musteri })
            if (!await rolYoneticisi.RoleExistsAsync(rol))
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));

        foreach (var p in PersonelListesi)
        {
            if (await kullaniciYoneticisi.FindByEmailAsync(p.Email) != null) continue;

            var kullanici = new Kullanici { UserName = p.Email, Email = p.Email, AdSoyad = p.AdSoyad, EmailConfirmed = true };
            var sonuc = await kullaniciYoneticisi.CreateAsync(kullanici, p.Sifre);
            if (sonuc.Succeeded)
                await kullaniciYoneticisi.AddToRoleAsync(kullanici, p.Rol);
        }
    }
}
