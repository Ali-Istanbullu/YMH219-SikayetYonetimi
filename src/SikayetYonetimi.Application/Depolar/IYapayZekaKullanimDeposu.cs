using SikayetYonetimi.Domain.YapayZeka;

namespace SikayetYonetimi.Application.Depolar;

public interface IYapayZekaKullanimDeposu
{
    Task<YapayZekaKullanimi?> GetirAsync(Guid id, CancellationToken iptal);

    // Kullanicinin belirtilen andan sonraki kullanim zamanlari (kayan 24 saatlik kota icin).
    Task<IReadOnlyList<DateTimeOffset>> ZamanlariGetirAsync(Guid kullaniciId, DateTimeOffset sonrasi, CancellationToken iptal);

    void Ekle(YapayZekaKullanimi kullanim);

    // Belirtilen andan eski analizleri siler (kotada ve gecerlilikte artik islevi yok; vatandas metni gereksiz
    // yere saklanmasin). Donus: silinen kayit sayisi.
    Task<int> EskileriSilAsync(DateTimeOffset oncesi, CancellationToken iptal);
}
