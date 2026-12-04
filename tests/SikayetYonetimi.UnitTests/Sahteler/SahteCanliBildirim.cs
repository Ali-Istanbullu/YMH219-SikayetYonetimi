using SikayetYonetimi.Application.Bildirimler;

namespace SikayetYonetimi.UnitTests.Sahteler;

public sealed class SahteCanliBildirim : ICanliBildirim
{
    public List<(Guid DepartmanId, Guid SikayetId)> DepartmanBildirimleri { get; } = [];
    public List<Guid> YonlendirilmemisBildirimleri { get; } = [];

    public Task DepartmanaSikayetDustuAsync(Guid departmanId, Guid sikayetId, string baslik, string oncelik, CancellationToken iptal)
    {
        DepartmanBildirimleri.Add((departmanId, sikayetId));
        return Task.CompletedTask;
    }

    public Task YonlendirilmemisSikayetGeldiAsync(Guid sikayetId, string baslik, CancellationToken iptal)
    {
        YonlendirilmemisBildirimleri.Add(sikayetId);
        return Task.CompletedTask;
    }
}
