using MediatR;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class EpostaDogrulaIsleyici(IKimlikServisi kimlik) : IRequestHandler<EpostaDogrulaKomutu>
{
    public Task Handle(EpostaDogrulaKomutu k, CancellationToken iptal)
    {
        return kimlik.EpostaDogrulaAsync(k.KullaniciId, k.Kod, iptal);
    }
}
