using MediatR;
using SikayetYonetimi.Application.Bildirimler;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Domain.Sikayetler;
using SikayetYonetimi.Domain.YapayZeka;

namespace SikayetYonetimi.Application.Sikayetler;

internal sealed class SikayetOlusturIsleyici(
    IKullaniciBaglami kullanici,
    ISikayetDeposu sikayetler,
    IYapayZekaKullanimDeposu kullanimlar,
    IIslemBirimi islemBirimi,
    ICanliBildirim canliBildirim,
    OtomatikYonlendirici yonlendirici,
    ISaat saat) : IRequestHandler<SikayetOlusturKomutu, Guid>
{
    public async Task<Guid> Handle(SikayetOlusturKomutu komut, CancellationToken iptal)
    {
        Yetki.RolOlmali(kullanici, KullaniciRolu.Vatandas);
        DateTimeOffset simdi = saat.Simdi;

        Sikayet sikayet;
        if (komut.AnalizId is { } analizId)
        {
            YapayZekaKullanimi analiz = await kullanimlar.GetirAsync(analizId, iptal)
                ?? throw new BulunamadiHatasi("Analiz bulunamadı.");
            sikayet = Sikayet.Olustur(kullanici.KullaniciId, komut.Baslik, analiz.OrijinalMetin, komut.Metin, analiz.Sonuc, simdi);
            analiz.SikayeteBagla(kullanici.KullaniciId, sikayet.Id, simdi);
        }
        else
        {
            // Yapay zekasiz: departmani yapay zeka sessizce secer (hak dusmez); bulamazsa Yonlendirilmemis.
            Guid? departmanId = await yonlendirici.DepartmanBulAsync(komut.Metin, iptal);
            sikayet = Sikayet.Olustur(kullanici.KullaniciId, komut.Baslik, komut.Metin, komut.Metin, yapayZeka: null, simdi,
                departmanId);
        }

        sikayetler.Ekle(sikayet);
        await islemBirimi.KaydetAsync(iptal);
        await CanliBildirimGonderici.DurumaGoreAsync(canliBildirim, sikayet, iptal);
        return sikayet.Id;
    }
}
