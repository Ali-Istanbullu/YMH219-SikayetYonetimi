using MediatR;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class GirisYapIsleyici(IKimlikServisi kimlik) : IRequestHandler<GirisYapKomutu, OturumDto>
{
    public Task<OturumDto> Handle(GirisYapKomutu k, CancellationToken iptal)
    {
        return kimlik.GirisYapAsync(k.Eposta.Trim(), k.Sifre, iptal);
    }
}
