using MediatR;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Dosyalar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

internal sealed class EkIndirIsleyici(IKullaniciBaglami kullanici, ISikayetDeposu sikayetler, IDosyaDeposu dosyalar)
    : IRequestHandler<EkIndirSorgusu, IndirilenEk>
{
    public async Task<IndirilenEk> Handle(EkIndirSorgusu sorgu, CancellationToken iptal)
    {
        Sikayet sikayet = await sikayetler.GetirAsync(sorgu.SikayetId, kullanici, iptal);
        Ek ek = sikayet.Ekler.FirstOrDefault(e => e.Id == sorgu.EkId) ?? throw new BulunamadiHatasi("Dosya bulunamadı.");
        Stream icerik = await dosyalar.AcAsync(ek.DepoAnahtari, iptal);
        return new IndirilenEk(icerik, ek.DosyaAdi, ek.IcerikTuru);
    }
}
