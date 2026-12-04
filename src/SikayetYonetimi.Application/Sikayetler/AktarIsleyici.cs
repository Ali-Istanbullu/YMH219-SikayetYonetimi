using MediatR;
using SikayetYonetimi.Application.Bildirimler;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Domain.Departmanlar;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

internal sealed class AktarIsleyici(
    IKullaniciBaglami kullanici,
    ISikayetDeposu sikayetler,
    IDepartmanDeposu departmanlar,
    IIslemBirimi islemBirimi,
    ICanliBildirim canliBildirim,
    ISaat saat) : IRequestHandler<AktarKomutu>
{
    public async Task Handle(AktarKomutu komut, CancellationToken iptal)
    {
        Sikayet sikayet = await sikayetler.GetirAsync(komut.SikayetId, kullanici, iptal);
        Yetki.DepartmanCalisaniOlmali(kullanici, sikayet);
        Departman hedef = await AktifDepartman.GetirAsync(departmanlar, komut.YeniDepartmanId, iptal);
        sikayet.Aktar(hedef.Id, komut.Sebep, kullanici.KullaniciId, saat.Simdi);
        await islemBirimi.KaydetAsync(iptal);
        await CanliBildirimGonderici.DurumaGoreAsync(canliBildirim, sikayet, iptal);
    }
}
