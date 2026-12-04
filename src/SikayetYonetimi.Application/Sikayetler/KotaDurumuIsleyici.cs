using MediatR;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Contracts.YapayZeka;
using SikayetYonetimi.Domain.YapayZeka;

namespace SikayetYonetimi.Application.Sikayetler;

internal sealed class KotaDurumuIsleyici(IKullaniciBaglami kullanici, IYapayZekaKullanimDeposu kullanimlar, ISaat saat)
    : IRequestHandler<KotaDurumuSorgusu, KotaDurumuDto>
{
    public async Task<KotaDurumuDto> Handle(KotaDurumuSorgusu sorgu, CancellationToken iptal)
    {
        Yetki.RolOlmali(kullanici, KullaniciRolu.Vatandas);
        DateTimeOffset simdi = saat.Simdi;
        IReadOnlyList<DateTimeOffset> zamanlar =
            await kullanimlar.ZamanlariGetirAsync(kullanici.KullaniciId, simdi - YapayZekaKotasi.Pencere, iptal);
        return new KotaDurumuDto(YapayZekaKotasi.KalanHak(zamanlar, simdi), YapayZekaKotasi.YenilenmeZamani(zamanlar, simdi));
    }
}
