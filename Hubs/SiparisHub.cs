using Microsoft.AspNetCore.SignalR;
using RestoranSistemi.Models;

namespace RestoranSistemi.Hubs;

// SignalR merkezi. Tarayıcılar buraya bağlanır ve bir gruba katılır:
//   "mutfak"     -> şeflerin ekranı
//   "salon"      -> garsonun adisyon ekranı
//   "masa-{kod}" -> o masadaki müşterinin telefonu
//   "karsilama"  -> ana sayfa (masa QR'larındaki Boş / Dolu yazıları canlı değişsin)
// Sipariş durumu değişince sunucu ilgili gruplara "guncelle" mesajı yollar,
// sayfalar da kendi listesini yeniden çeker. Sayfayı yenilemeye gerek kalmaz.
public class SiparisHub : Hub
{
    public async Task Katil(string grup)
    {
        var izinli = grup switch
        {
            "mutfak" => Context.User?.IsInRole(Roller.Sef) == true,
            "salon" => Context.User?.IsInRole(Roller.Garson) == true,
            "karsilama" => true,
            _ => grup.StartsWith("masa-") && grup.Length <= 20
        };

        if (izinli)
            await Groups.AddToGroupAsync(Context.ConnectionId, grup);
    }
}
