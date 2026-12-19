using System.Collections.Concurrent;

namespace RestoranSistemi.Servisler;

// Garson bir masayı taşıdığında ya da başka masayla birleştirdiğinde, müşterinin telefonundaki
// eski masa sayfası yeni masaya yönlendirilir. Anahtar, müşterinin çerezindeki oturma kimliğidir
// ("{masaKodu}.{oturmaZamani}"), değer yeni masanın oturma kimliği.
// Bellekte tutulur: uygulama yeniden başlarsa müşteri yeni masanın QR'ını okutarak devam eder.
public class MasaYonlendirici
{
    private readonly ConcurrentDictionary<string, string> _yonler = new();

    public void Ekle(string eskiOturma, string yeniOturma)
    {
        if (eskiOturma != yeniOturma) _yonler[eskiOturma] = yeniOturma;
    }

    // Masa üst üste taşındıysa (3 -> 5 -> 8) zincirin sonuna kadar gider.
    public string? Bul(string oturma)
    {
        string? sonuc = null;
        for (var i = 0; i < 10 && _yonler.TryGetValue(oturma, out var sonraki); i++)
            sonuc = oturma = sonraki;
        return sonuc;
    }

    public static string Kimlik(string kod, DateTime oturma) => $"{kod}.{oturma.Ticks}";
}
