using MediatR;
using SikayetYonetimi.Application.Bildirimler;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

internal sealed class OtoCozumCevaplaIsleyici(
    IKullaniciBaglami kullanici,
    ISikayetDeposu sikayetler,
    IIslemBirimi islemBirimi,
    ICanliBildirim canliBildirim,
    ISaat saat) : IRequestHandler<OtoCozumCevaplaKomutu>
{
    public async Task Handle(OtoCozumCevaplaKomutu komut, CancellationToken iptal)
    {
        Yetki.RolOlmali(kullanici, KullaniciRolu.Vatandas);
        Sikayet sikayet = await sikayetler.GetirAsync(komut.SikayetId, kullanici, iptal);
        if (komut.Cozdu)
        {
            sikayet.OtoCozumuKabulEt(kullanici.KullaniciId, saat.Simdi);
        }
        else
        {
            sikayet.OtoCozumuReddet(kullanici.KullaniciId, saat.Simdi);
        }
        await islemBirimi.KaydetAsync(iptal);
        if (!komut.Cozdu)
        {
            await CanliBildirimGonderici.DurumaGoreAsync(canliBildirim, sikayet, iptal);
        }
    }
}
