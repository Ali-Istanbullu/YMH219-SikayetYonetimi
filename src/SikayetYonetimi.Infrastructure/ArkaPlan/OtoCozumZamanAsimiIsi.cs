using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SikayetYonetimi.Application.ArkaPlan;

namespace SikayetYonetimi.Infrastructure.ArkaPlan;

// Saatte bir: 3 gun cevapsiz kalan otomatik cozumleri kabul edilmis sayar (kural Domain'de).
internal sealed class OtoCozumZamanAsimiIsi(IServiceScopeFactory kapsamlar, TimeProvider zaman, ILogger<OtoCozumZamanAsimiIsi> log)
    : PeriyodikIs(kapsamlar, zaman, log)
{
    protected override TimeSpan Aralik => TimeSpan.FromHours(1);

    protected override async Task CalistirAsync(IServiceProvider servisler, CancellationToken iptal)
    {
        int adet = await servisler.GetRequiredService<IMediator>().Send(new OtoCozumZamanAsimiKomutu(), iptal);
        if (adet > 0)
        {
            log.LogInformation("Zaman asimi: {Adet} otomatik cozum kabul edildi sayildi.", adet);
        }
    }
}
