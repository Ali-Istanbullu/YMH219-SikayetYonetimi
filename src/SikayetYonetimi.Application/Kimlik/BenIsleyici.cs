using MediatR;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class BenIsleyici(IKimlikServisi kimlik, IKullaniciBaglami kullanici) : IRequestHandler<BenSorgusu, KullaniciDto>
{
    public Task<KullaniciDto> Handle(BenSorgusu sorgu, CancellationToken iptal) => kimlik.KullaniciGetirAsync(kullanici.KullaniciId, iptal);
}
