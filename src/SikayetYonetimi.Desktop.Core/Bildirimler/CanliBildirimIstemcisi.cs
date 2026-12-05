using Microsoft.AspNetCore.Http.Connections.Client;
using Microsoft.AspNetCore.SignalR.Client;
using SikayetYonetimi.Contracts.Bildirimler;
using SikayetYonetimi.Desktop.Core.Api;
using SikayetYonetimi.Desktop.Core.Gunluk;

namespace SikayetYonetimi.Desktop.Core.Bildirimler;

// Sunucudan anlik bildirim (SignalR). Calisana kendi departmanina dusen sikayet, admine yonlendirilmemis sikayet.
public interface ICanliBildirimIstemcisi : IAsyncDisposable
{
    event Action<SikayetBildirimiDto>? SikayetDustu;
    event Action<SikayetBildirimiDto>? YonlendirilmemisSikayet;

    Task BaslatAsync(CancellationToken iptal);
    Task DurdurAsync();
}

// Baglanti koparsa kendiliginden yeniden baglanir (0, 2, 10, 30 sn, sonra her 30 sn). Ilk baglanti da olmazsa ayni
// araliklarla dener. Bildirim kacarsa sorun degil: liste her acilista sunucudan yuklenir; bildirim sadece uyari.
public sealed class CanliBildirimIstemcisi(ApiIstemcisi api, IGunlukcu gunluk, Action<HttpConnectionOptions>? baglantiAyari = null)
    : ICanliBildirimIstemcisi
{
    private static readonly TimeSpan[] Bekleme = [TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30)];
    private HubConnection? _baglanti;
    private CancellationTokenSource? _durdur;

    public event Action<SikayetBildirimiDto>? SikayetDustu;
    public event Action<SikayetBildirimiDto>? YonlendirilmemisSikayet;

    public async Task BaslatAsync(CancellationToken iptal)
    {
        if (_baglanti is not null) return;
        Uri adres = new(api.SunucuAdresi ?? throw new InvalidOperationException("Sunucu adresi yok."), CanliBildirimAdlari.HubAdresi.TrimStart('/'));
        _durdur = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        _baglanti = new HubConnectionBuilder()
            .WithUrl(adres, o =>
            {
                o.AccessTokenProvider = () => api.GecerliErisimAnahtariAsync();
                baglantiAyari?.Invoke(o);
            })
            .WithAutomaticReconnect(new SonsuzDeneme())
            .Build();
        _baglanti.On<SikayetBildirimiDto>(CanliBildirimAdlari.SikayetDustu, b => SikayetDustu?.Invoke(b));
        _baglanti.On<SikayetBildirimiDto>(CanliBildirimAdlari.YonlendirilmemisSikayet, b => YonlendirilmemisSikayet?.Invoke(b));
        _baglanti.Reconnecting += h => { gunluk.Uyari($"Canli bildirim baglantisi koptu, yeniden deneniyor: {h?.Message}"); return Task.CompletedTask; };
        _baglanti.Reconnected += _ => { gunluk.Bilgi("Canli bildirim baglantisi yeniden kuruldu."); return Task.CompletedTask; };

        await IlkBaglantiAsync(_baglanti, _durdur.Token);
    }

    private async Task IlkBaglantiAsync(HubConnection baglanti, CancellationToken iptal)
    {
        for (int deneme = 0; ; deneme++)
        {
            try
            {
                await baglanti.StartAsync(iptal);
                gunluk.Bilgi("Canli bildirim baglantisi kuruldu.");
                return;
            }
            catch (Exception hata) when (hata is HttpRequestException or System.Net.WebSockets.WebSocketException or InvalidOperationException
                                         or ApiHatasi)
            {
                gunluk.Uyari($"Canli bildirim baglantisi kurulamadi ({deneme + 1}. deneme): {hata.Message}");
                await Task.Delay(Bekleme[Math.Min(deneme + 1, Bekleme.Length - 1)], iptal);
            }
        }
    }

    public async Task DurdurAsync()
    {
        if (_baglanti is null) return;
        _durdur?.Cancel();
        try
        {
            await _baglanti.DisposeAsync();
        }
        finally
        {
            _baglanti = null;
            _durdur?.Dispose();
            _durdur = null;
        }
    }

    public async ValueTask DisposeAsync() => await DurdurAsync();

    private sealed class SonsuzDeneme : IRetryPolicy
    {
        public TimeSpan? NextRetryDelay(RetryContext baglam) => Bekleme[Math.Min(baglam.PreviousRetryCount, Bekleme.Length - 1)];
    }
}
