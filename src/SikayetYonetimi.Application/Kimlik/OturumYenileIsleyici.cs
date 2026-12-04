using MediatR;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class OturumYenileIsleyici(IKimlikServisi kimlik) : IRequestHandler<OturumYenileKomutu, OturumDto>
{
    public Task<OturumDto> Handle(OturumYenileKomutu k, CancellationToken iptal)
    {
        return kimlik.OturumYenileAsync(k.YenilemeAnahtari, iptal);
    }
}
