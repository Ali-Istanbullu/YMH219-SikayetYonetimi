using MediatR;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class DogrulamaMailiniTekrarGonderIsleyici(IKimlikServisi kimlik) : IRequestHandler<DogrulamaMailiniTekrarGonderKomutu>
{
    public Task Handle(DogrulamaMailiniTekrarGonderKomutu k, CancellationToken iptal)
    {
        return kimlik.DogrulamaMailiniTekrarGonderAsync(k.Eposta.Trim(), iptal);
    }
}
