using MediatR;
using SikayetYonetimi.Application.Bildirimler;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Application.Sikayetler;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.ArkaPlan;

// Sistem islemi (kullanici yok): API'den degil, sadece arka plan servisinden cagrilir.
internal sealed class OtoCozumZamanAsimiIsleyici(
    ISikayetDeposu sikayetler,
    IIslemBirimi islemBirimi,
    ICanliBildirim canliBildirim,
    ISaat saat) : IRequestHandler<OtoCozumZamanAsimiKomutu, int>
{
    public async Task<int> Handle(OtoCozumZamanAsimiKomutu komut, CancellationToken iptal)
    {
        DateTimeOffset simdi = saat.Simdi;
        IReadOnlyList<Sikayet> adaylar = await sikayetler.OtoCozumZamaniDolanlariGetirAsync(simdi - Sikayet.OtoCozumBeklemeSuresi, komut.PartiBoyutu, iptal);
        List<Sikayet> dusenler = [.. adaylar.Where(s => s.OtoCozumZamanAsiminiUygula(simdi))];
        if (dusenler.Count == 0)
        {
            return 0;
        }
        await islemBirimi.KaydetAsync(iptal);
        foreach (Sikayet sikayet in dusenler)
        {
            await CanliBildirimGonderici.DurumaGoreAsync(canliBildirim, sikayet, iptal);
        }
        return dusenler.Count;
    }
}
