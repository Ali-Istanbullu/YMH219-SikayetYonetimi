using MediatR;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class CikisYapIsleyici(IKimlikServisi kimlik) : IRequestHandler<CikisYapKomutu>
{
    public Task Handle(CikisYapKomutu k, CancellationToken iptal)
    {
        return kimlik.CikisYapAsync(k.YenilemeAnahtari, iptal);
    }
}
