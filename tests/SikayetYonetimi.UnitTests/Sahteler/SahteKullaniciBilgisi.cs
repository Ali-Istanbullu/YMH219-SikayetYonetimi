using SikayetYonetimi.Application.Kullanicilar;

namespace SikayetYonetimi.UnitTests.Sahteler;

public sealed class SahteKullaniciBilgisi : IKullaniciBilgisi
{
    public Dictionary<Guid, string> Epostalar { get; } = [];

    public Task<string?> EpostaGetirAsync(Guid kullaniciId, CancellationToken iptal) =>
        Task.FromResult(Epostalar.GetValueOrDefault(kullaniciId));
}
