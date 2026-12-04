using MediatR;
using SikayetYonetimi.Application.Maskeleme;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Application.YapayZeka;
using SikayetYonetimi.Contracts.YapayZeka;

namespace SikayetYonetimi.Application.Sikayetler;

internal sealed class KurumsalDileCevirIsleyici(IKullaniciBaglami kullanici, IYapayZekaServisi yapayZeka, KisiselVeriMaskeleyici maskeleyici)
    : IRequestHandler<KurumsalDileCevirKomutu, KurumsalCevapDto>
{
    public async Task<KurumsalCevapDto> Handle(KurumsalDileCevirKomutu komut, CancellationToken iptal)
    {
        Yetki.RolOlmali(kullanici, KullaniciRolu.Calisan);
        MaskeliMetin maskeli = maskeleyici.Maskele(komut.Metin.Trim());
        string kurumsal = await yapayZeka.KurumsalDileCevirAsync(maskeli.Metin, iptal);
        return new KurumsalCevapDto(maskeli.GeriAc(kurumsal.Trim()));
    }
}
