using MediatR;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Ortak;

namespace SikayetYonetimi.Application.ArkaPlan;

internal sealed class EskiAnalizTemizligiIsleyici(IYapayZekaKullanimDeposu kullanimlar, ISaat saat)
    : IRequestHandler<EskiAnalizTemizligiKomutu, int>
{
    public static readonly TimeSpan SaklamaSuresi = TimeSpan.FromDays(2);

    public Task<int> Handle(EskiAnalizTemizligiKomutu komut, CancellationToken iptal) =>
        kullanimlar.EskileriSilAsync(saat.Simdi - SaklamaSuresi, iptal);
}
