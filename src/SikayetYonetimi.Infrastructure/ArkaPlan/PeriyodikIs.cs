using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SikayetYonetimi.Infrastructure.ArkaPlan;

// Belli araliklarla calisan arka plan isi. Her tur kendi DI kapsaminda (DbContext turlar arasinda paylasilmaz).
// Bir turdaki hata loglanir, servis durmaz: bir sonraki turda tekrar denenir.
// Ilk tur uygulama acildiktan kisa sure sonra (uzun sure kapali kalan sunucu birikmis isi hemen yapsin).
internal abstract class PeriyodikIs(IServiceScopeFactory kapsamlar, TimeProvider zaman, ILogger log) : BackgroundService
{
    private static readonly TimeSpan IlkGecikme = TimeSpan.FromSeconds(30);

    protected TimeProvider Zaman => zaman;

    protected abstract TimeSpan Aralik { get; }

    protected abstract Task CalistirAsync(IServiceProvider servisler, CancellationToken iptal);

    protected override async Task ExecuteAsync(CancellationToken durdur)
    {
        try
        {
            await Task.Delay(IlkGecikme, zaman, durdur);
            using var zamanlayici = new PeriodicTimer(Aralik, zaman);
            do
            {
                await TurAsync(durdur);
            }
            while (await zamanlayici.WaitForNextTickAsync(durdur));
        }
        catch (OperationCanceledException) when (durdur.IsCancellationRequested)
        {
            // uygulama kapaniyor
        }
    }

    private async Task TurAsync(CancellationToken durdur)
    {
        try
        {
            await using AsyncServiceScope kapsam = kapsamlar.CreateAsyncScope();
            await CalistirAsync(kapsam.ServiceProvider, durdur);
        }
        catch (Exception hata) when (hata is not OperationCanceledException)
        {
            log.LogError(hata, "Arka plan isi basarisiz: {Is}. Bir sonraki turda tekrar denenecek.", GetType().Name);
        }
    }
}
