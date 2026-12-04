using MediatR;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class CalisanlarIsleyici(IKimlikServisi kimlik, IKullaniciBaglami kullanici)
    : IRequestHandler<CalisanlarSorgusu, IReadOnlyList<CalisanDto>>
{
    public Task<IReadOnlyList<CalisanDto>> Handle(CalisanlarSorgusu sorgu, CancellationToken iptal)
    {
        Yetki.RolOlmali(kullanici, KullaniciRolu.Admin);
        return kimlik.CalisanlariListeleAsync(iptal);
    }
}
