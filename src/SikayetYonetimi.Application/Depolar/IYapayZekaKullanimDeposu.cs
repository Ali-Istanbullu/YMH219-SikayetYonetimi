using SikayetYonetimi.Domain.YapayZeka;

namespace SikayetYonetimi.Application.Depolar;

public interface IYapayZekaKullanimDeposu
{
    Task<YapayZekaKullanimi?> GetirAsync(Guid id, CancellationToken iptal);

    // Kullanicinin belirtilen andan sonraki kullanim zamanlari (kayan 24 saatlik kota icin).
    Task<IReadOnlyList<DateTimeOffset>> ZamanlariGetirAsync(Guid kullaniciId, DateTimeOffset sonrasi, CancellationToken iptal);

    void Ekle(YapayZekaKullanimi kullanim);
}
