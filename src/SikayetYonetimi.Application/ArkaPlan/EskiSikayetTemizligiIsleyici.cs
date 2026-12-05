using MediatR;
using Microsoft.Extensions.Logging;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Dosyalar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.ArkaPlan;

// Once kayitlar silinir, sonra depodaki dosyalar. Dosya silinemezse (ornegin elle silinmis) loglanir, devam edilir;
// kayit silinip dosya kalirsa "sahipsiz dosya" olur ama kullanici verisi gorunmez; tersi (dosya silindi, kayit kaldi)
// kirik ek gosterirdi.
internal sealed class EskiSikayetTemizligiIsleyici(
    ISikayetDeposu sikayetler,
    IDosyaDeposu dosyalar,
    IIslemBirimi islemBirimi,
    ISaat saat,
    ILogger<EskiSikayetTemizligiIsleyici> log) : IRequestHandler<EskiSikayetTemizligiKomutu, int>
{
    public async Task<int> Handle(EskiSikayetTemizligiKomutu komut, CancellationToken iptal)
    {
        DateTimeOffset simdi = saat.Simdi;
        IReadOnlyList<Sikayet> adaylar = await sikayetler.SilinecekleriGetirAsync(simdi - Sikayet.SaklamaSuresi, komut.PartiBoyutu, iptal);
        List<Sikayet> silinecekler = [.. adaylar.Where(s => s.SilinebilirMi(simdi))];
        if (silinecekler.Count == 0)
        {
            return 0;
        }
        List<string> anahtarlar = [.. silinecekler.SelectMany(s => s.Ekler).Select(e => e.DepoAnahtari)];
        foreach (Sikayet sikayet in silinecekler)
        {
            sikayetler.Sil(sikayet);
        }
        await islemBirimi.KaydetAsync(iptal);

        foreach (string anahtar in anahtarlar)
        {
            try
            {
                await dosyalar.SilAsync(anahtar, iptal);
            }
            catch (IOException hata)
            {
                log.LogWarning(hata, "Eski sikayetin eki silinemedi: {Anahtar}", anahtar);
            }
        }
        return silinecekler.Count;
    }
}
