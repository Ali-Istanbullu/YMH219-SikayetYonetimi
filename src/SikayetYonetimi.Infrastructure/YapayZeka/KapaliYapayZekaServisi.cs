using SikayetYonetimi.Application.YapayZeka;

namespace SikayetYonetimi.Infrastructure.YapayZeka;

// Saglayici "Yok": yapay zeka kapali. Her cagri YapayZekaKullanilamiyorHatasi (-> 503, kota dusmez);
// sikayet yine alinir, departmana atamayi calisan/admin yapar (Ali karari: "AI yoksa yine alinsin").
internal sealed class KapaliYapayZekaServisi : IYapayZekaServisi
{
    private const string Sebep = "Yapay zeka hizmeti şu an kapalı.";

    public Task<YapayZekaAnalizi> SikayetiAnalizEtAsync(string maskeliMetin, IReadOnlyList<string> departmanlar, CancellationToken iptal) =>
        throw new YapayZekaKullanilamiyorHatasi(Sebep);

    public Task<string> KurumsalDileCevirAsync(string maskeliMetin, CancellationToken iptal) =>
        throw new YapayZekaKullanilamiyorHatasi(Sebep);
}
