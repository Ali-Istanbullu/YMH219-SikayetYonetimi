using MediatR;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class SifreBelirleIsleyici(IKimlikServisi kimlik) : IRequestHandler<SifreBelirleKomutu>
{
    public Task Handle(SifreBelirleKomutu k, CancellationToken iptal)
    {
        return kimlik.SifreBelirleAsync(k.KullaniciId, k.Kod, k.YeniSifre, iptal);
    }
}
