using MediatR;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class KayitOlIsleyici(IKimlikServisi kimlik) : IRequestHandler<KayitOlKomutu>
{
    public Task Handle(KayitOlKomutu k, CancellationToken iptal)
    {
        return kimlik.VatandasKaydetAsync(k.AdSoyad.Trim(), k.Eposta.Trim(), k.Sifre, iptal);
    }
}
