using MediatR;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

internal sealed class MesajYazIsleyici(IKullaniciBaglami kullanici, ISikayetDeposu sikayetler, IIslemBirimi islemBirimi, ISaat saat)
    : IRequestHandler<MesajYazKomutu, MesajDto>
{
    public async Task<MesajDto> Handle(MesajYazKomutu komut, CancellationToken iptal)
    {
        Yetki.RolOlmali(kullanici, KullaniciRolu.Vatandas, KullaniciRolu.Calisan);
        Sikayet sikayet = await sikayetler.GetirAsync(komut.SikayetId, kullanici, iptal);
        Mesaj mesaj = kullanici.Rol == KullaniciRolu.Vatandas
            ? sikayet.VatandasMesajiEkle(kullanici.KullaniciId, komut.Metin, saat.Simdi)
            : sikayet.CalisanMesajiEkle(kullanici.KullaniciId, komut.Metin, saat.Simdi);
        await islemBirimi.KaydetAsync(iptal);
        return SikayetDonusturucu.Mesaj(mesaj);
    }
}
