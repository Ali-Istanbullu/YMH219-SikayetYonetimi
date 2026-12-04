using SikayetYonetimi.Application.YapayZeka;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.UnitTests.Sahteler;

// Gelen metni kaydeder (maskeleme dogru mu diye bakmak icin); istenen cevabi ya da "kullanilamiyor" hatasini dondurur.
public sealed class SahteYapayZeka : IYapayZekaServisi
{
    public string? SonGelenMetin { get; private set; }
    public IReadOnlyList<string> SonGelenDepartmanlar { get; private set; } = [];
    public bool Calismiyor { get; set; }
    public Func<string, YapayZekaAnalizi> Analiz { get; set; } =
        metin => new YapayZekaAnalizi("Düzeltilmiş: " + metin, Duygu.Notr, null, null);

    public Task<YapayZekaAnalizi> SikayetiAnalizEtAsync(string maskeliMetin, IReadOnlyList<string> departmanlar, CancellationToken iptal)
    {
        SonGelenMetin = maskeliMetin;
        SonGelenDepartmanlar = departmanlar;
        return Calismiyor ? throw new YapayZekaKullanilamiyorHatasi("test") : Task.FromResult(Analiz(maskeliMetin));
    }

    public Task<string> KurumsalDileCevirAsync(string maskeliMetin, CancellationToken iptal)
    {
        SonGelenMetin = maskeliMetin;
        return Calismiyor ? throw new YapayZekaKullanilamiyorHatasi("test") : Task.FromResult("Sayın vatandaşımız, " + maskeliMetin);
    }
}
