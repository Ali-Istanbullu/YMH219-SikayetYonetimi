using Microsoft.AspNetCore.SignalR;
using SikayetYonetimi.Application.Bildirimler;
using SikayetYonetimi.Contracts.Bildirimler;

namespace SikayetYonetimi.Api.Bildirimler;

// Application'in canli bildirim arayuzunun SignalR uygulamasi. Bagli kimse yoksa mesaj kaybolur (sorun degil:
// calisan uygulamayi acinca listeyi zaten sunucudan yukler; bildirim sadece "yeni geldi" uyarisi).
internal sealed class SignalRCanliBildirim(IHubContext<BildirimHub> hub) : ICanliBildirim
{
    public Task DepartmanaSikayetDustuAsync(Guid departmanId, Guid sikayetId, string baslik, string oncelik, CancellationToken iptal) =>
        hub.Clients.Group(BildirimHub.DepartmanGrubu(departmanId))
            .SendAsync(CanliBildirimAdlari.SikayetDustu, new SikayetBildirimiDto(sikayetId, baslik, oncelik), iptal);

    public Task YonlendirilmemisSikayetGeldiAsync(Guid sikayetId, string baslik, CancellationToken iptal) =>
        hub.Clients.Group(BildirimHub.AdminGrubu)
            .SendAsync(CanliBildirimAdlari.YonlendirilmemisSikayet, new SikayetBildirimiDto(sikayetId, baslik, null), iptal);
}
