using Microsoft.Extensions.Logging;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Maskeleme;
using SikayetYonetimi.Application.YapayZeka;
using SikayetYonetimi.Domain.Departmanlar;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

// Vatandas yapay zekayi KULLANMADAN gonderdiginde departmani ve duyguyu (-> oncelik) sessizce yapay zekaya buldurur
// (Ali kararlari 15.12). Vatandasin hakki dusmez, metni degismez, oto-cozum kullanilmaz. Metin yine maskeli gider.
// Yapay zeka calismazsa ya da cevap vermezse (en cok 10 sn) null: Yonlendirilmemis, Normal. Listede olmayan departman
// derse departman bos kalir (Yonlendirilmemis) ama duygu kullanilir.
internal sealed class OtomatikYonlendirici(
    IYapayZekaServisi yapayZeka,
    IDepartmanDeposu departmanlar,
    KisiselVeriMaskeleyici maskeleyici,
    ILogger<OtomatikYonlendirici> log)
{
    public static readonly TimeSpan EnUzunSure = TimeSpan.FromSeconds(10);

    public async Task<OtomatikSiniflama?> SiniflaAsync(string metin, CancellationToken iptal)
    {
        IReadOnlyList<Departman> aktifler = await departmanlar.ListeleAsync(sadeceAktif: true, iptal);
        using var sinir = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        sinir.CancelAfter(EnUzunSure);
        try
        {
            YapayZekaAnalizi analiz = await yapayZeka.SikayetiAnalizEtAsync(maskeleyici.Maskele(metin.Trim()).Metin,
                aktifler.Select(d => d.Ad).ToList(), sinir.Token);
            Guid? departmanId = aktifler.FirstOrDefault(d =>
                string.Equals(d.Ad, analiz.DepartmanAdi?.Trim(), StringComparison.CurrentCultureIgnoreCase))?.Id;
            return new OtomatikSiniflama(departmanId, analiz.Duygu);
        }
        catch (YapayZekaKullanilamiyorHatasi hata)
        {
            log.LogInformation(hata, "Otomatik yonlendirme yapilamadi, sikayet Yonlendirilmemis kuyruguna");
            return null;
        }
        catch (OperationCanceledException) when (!iptal.IsCancellationRequested)
        {
            log.LogInformation("Otomatik yonlendirme {Sure} sn'de bitmedi, sikayet Yonlendirilmemis kuyruguna",
                EnUzunSure.TotalSeconds);
            return null;
        }
    }
}
