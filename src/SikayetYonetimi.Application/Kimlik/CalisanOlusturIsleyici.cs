using MediatR;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class CalisanOlusturIsleyici(IKimlikServisi kimlik, IKullaniciBaglami kullanici) : IRequestHandler<CalisanOlusturKomutu, CalisanDto>
{
    public Task<CalisanDto> Handle(CalisanOlusturKomutu k, CancellationToken iptal)
    {
        Yetki.RolOlmali(kullanici, KullaniciRolu.Admin);
        return kimlik.CalisanOlusturAsync(k.AdSoyad.Trim(), k.Eposta.Trim(), k.DepartmanId, iptal);
    }
}
