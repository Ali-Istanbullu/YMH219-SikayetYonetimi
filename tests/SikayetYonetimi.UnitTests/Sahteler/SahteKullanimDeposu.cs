using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Domain.YapayZeka;

namespace SikayetYonetimi.UnitTests.Sahteler;

public sealed class SahteKullanimDeposu : IYapayZekaKullanimDeposu
{
    public List<YapayZekaKullanimi> Kayitlar { get; } = [];

    public Task<YapayZekaKullanimi?> GetirAsync(Guid id, CancellationToken iptal) => Task.FromResult(Kayitlar.FirstOrDefault(k => k.Id == id));

    public Task<IReadOnlyList<DateTimeOffset>> ZamanlariGetirAsync(Guid kullaniciId, DateTimeOffset sonrasi, CancellationToken iptal) =>
        Task.FromResult<IReadOnlyList<DateTimeOffset>>([.. Kayitlar.Where(k => k.KullaniciId == kullaniciId && k.Zaman > sonrasi).Select(k => k.Zaman)]);

    public void Ekle(YapayZekaKullanimi kullanim) => Kayitlar.Add(kullanim);

    public Task<int> EskileriSilAsync(DateTimeOffset oncesi, CancellationToken iptal) =>
        Task.FromResult(Kayitlar.RemoveAll(k => k.Zaman < oncesi));
}
