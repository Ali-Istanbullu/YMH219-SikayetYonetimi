using SikayetYonetimi.Application.Raporlar;

namespace SikayetYonetimi.UnitTests.Sahteler;

// PDF cizmez: gelen rapor verisini saklar (testler sayilari ve listeyi buradan kontrol eder).
public sealed class SahtePdfRaporUretici : IPdfRaporUretici
{
    public IstatistikRaporuVerisi? SonVeri { get; private set; }

    public byte[] IstatistikRaporu(IstatistikRaporuVerisi veri)
    {
        SonVeri = veri;
        return "%PDF-sahte"u8.ToArray();
    }
}
