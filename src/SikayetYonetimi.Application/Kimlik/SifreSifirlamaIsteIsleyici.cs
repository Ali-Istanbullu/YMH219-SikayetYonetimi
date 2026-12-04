using MediatR;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class SifreSifirlamaIsteIsleyici(IKimlikServisi kimlik) : IRequestHandler<SifreSifirlamaIsteKomutu>
{
    public Task Handle(SifreSifirlamaIsteKomutu k, CancellationToken iptal)
    {
        return kimlik.SifreSifirlamaIsteAsync(k.Eposta.Trim(), iptal);
    }
}
