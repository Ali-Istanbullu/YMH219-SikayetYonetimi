using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SikayetYonetimi.Application.ArkaPlan;
using SikayetYonetimi.Infrastructure.Veritabani;

namespace SikayetYonetimi.Infrastructure.ArkaPlan;

// Gunde bir: 90 gunu gecen cozulmus sikayetler (ekleriyle), 2 gunu gecen yapay zeka analizleri,
// suresi dolmus yenileme anahtarlari silinir. Uc temizlik birbirinden bagimsiz: biri patlarsa digerleri yine calisir.
internal sealed class GunlukTemizlikIsi(IServiceScopeFactory kapsamlar, TimeProvider zaman, ILogger<GunlukTemizlikIsi> log)
    : PeriyodikIs(kapsamlar, zaman, log)
{
    protected override TimeSpan Aralik => TimeSpan.FromDays(1);

    protected override async Task CalistirAsync(IServiceProvider servisler, CancellationToken iptal)
    {
        var mediator = servisler.GetRequiredService<IMediator>();
        await AdimAsync("Eski sikayet", () => mediator.Send(new EskiSikayetTemizligiKomutu(), iptal));
        await AdimAsync("Eski yapay zeka analizi", () => mediator.Send(new EskiAnalizTemizligiKomutu(), iptal));
        await AdimAsync("Suresi dolmus yenileme anahtari", () =>
        {
            DateTimeOffset simdi = Zaman.GetUtcNow();
            return servisler.GetRequiredService<UygulamaVeritabani>().YenilemeAnahtarlari
                .Where(y => y.SonKullanma < simdi).ExecuteDeleteAsync(iptal);
        });
    }

    private async Task AdimAsync(string ad, Func<Task<int>> adim)
    {
        try
        {
            int adet = await adim();
            log.LogInformation("Temizlik: {Adet} {Ad} silindi.", adet, ad);
        }
        catch (Exception hata) when (hata is not OperationCanceledException)
        {
            log.LogError(hata, "Temizlik adimi basarisiz: {Ad}.", ad);
        }
    }
}
