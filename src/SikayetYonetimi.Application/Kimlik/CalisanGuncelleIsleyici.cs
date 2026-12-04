using MediatR;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class CalisanGuncelleIsleyici(IKimlikServisi kimlik, IKullaniciBaglami kullanici) : IRequestHandler<CalisanGuncelleKomutu, CalisanDto>
{
    public Task<CalisanDto> Handle(CalisanGuncelleKomutu k, CancellationToken iptal)
    {
        Yetki.RolOlmali(kullanici, KullaniciRolu.Admin);
        return kimlik.CalisanGuncelleAsync(k.CalisanId, k.DepartmanId, k.Aktif, iptal);
    }
}
