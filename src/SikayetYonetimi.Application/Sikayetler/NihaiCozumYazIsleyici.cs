using MediatR;
using Microsoft.Extensions.Logging;
using SikayetYonetimi.Application.Bildirimler;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Kullanicilar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

// Once cozum veritabanina yazilir, sonra mail gonderilir. Mail gonderilemezse cozum geri ALINMAZ
// (vatandas sitede gorur); hata loglanir. Tersi (mail gitti ama kayit olmadi) daha kotu olurdu.
internal sealed class NihaiCozumYazIsleyici(
    IKullaniciBaglami kullanici,
    ISikayetDeposu sikayetler,
    IIslemBirimi islemBirimi,
    IKullaniciBilgisi kullaniciBilgisi,
    IMailServisi mail,
    ISaat saat,
    ILogger<NihaiCozumYazIsleyici> log) : IRequestHandler<NihaiCozumYazKomutu>
{
    public async Task Handle(NihaiCozumYazKomutu komut, CancellationToken iptal)
    {
        Sikayet sikayet = await sikayetler.GetirAsync(komut.SikayetId, kullanici, iptal);
        Yetki.DepartmanCalisaniOlmali(kullanici, sikayet);
        Mesaj cozum = sikayet.NihaiCozumYaz(kullanici.KullaniciId, komut.Metin, saat.Simdi);
        await islemBirimi.KaydetAsync(iptal);

        string? eposta = await kullaniciBilgisi.EpostaGetirAsync(sikayet.VatandasId, iptal);
        if (eposta is null)
        {
            log.LogWarning("Nihai cozum maili gonderilemedi: vatandasin e-postasi yok. Sikayet {SikayetId}", sikayet.Id);
            return;
        }
        try
        {
            await mail.NihaiCozumBildirAsync(eposta, sikayet.Baslik, cozum.Metin, iptal);
        }
        catch (MailGonderilemediHatasi hata)
        {
            log.LogError(hata, "Nihai cozum maili gonderilemedi. Sikayet {SikayetId}", sikayet.Id);
        }
    }
}
