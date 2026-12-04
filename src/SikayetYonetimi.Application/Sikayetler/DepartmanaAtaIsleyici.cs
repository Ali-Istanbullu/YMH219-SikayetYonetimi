using MediatR;
using SikayetYonetimi.Application.Bildirimler;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Domain.Departmanlar;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

internal sealed class DepartmanaAtaIsleyici(
    IKullaniciBaglami kullanici,
    ISikayetDeposu sikayetler,
    IDepartmanDeposu departmanlar,
    IIslemBirimi islemBirimi,
    ICanliBildirim canliBildirim,
    ISaat saat) : IRequestHandler<DepartmanaAtaKomutu>
{
    public async Task Handle(DepartmanaAtaKomutu komut, CancellationToken iptal)
    {
        Yetki.RolOlmali(kullanici, KullaniciRolu.Admin);
        Sikayet sikayet = await sikayetler.GetirAsync(komut.SikayetId, kullanici, iptal);
        Departman hedef = await AktifDepartman.GetirAsync(departmanlar, komut.DepartmanId, iptal);
        sikayet.DepartmanaAta(hedef.Id, kullanici.KullaniciId, saat.Simdi);
        await islemBirimi.KaydetAsync(iptal);
        await CanliBildirimGonderici.DurumaGoreAsync(canliBildirim, sikayet, iptal);
    }
}
