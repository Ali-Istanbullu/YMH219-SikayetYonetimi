using Microsoft.Extensions.Logging;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Maskeleme;
using SikayetYonetimi.Application.YapayZeka;
using SikayetYonetimi.Domain.Departmanlar;

namespace SikayetYonetimi.Application.Sikayetler;

// Vatandas yapay zekayi KULLANMADAN gonderdiginde departmani sessizce yapay zekaya sectirir (Ali karari 15.12).
// Vatandasin hakki dusmez, metni degismez, oncelik/oto-cozum kullanilmaz: SADECE departman. Metin yine maskeli gider.
// Yapay zeka calismazsa, cevap vermezse (en cok 10 sn) ya da listede olmayan bir departman derse null: Yonlendirilmemis.
internal sealed class OtomatikYonlendirici(
    IYapayZekaServisi yapayZeka,
    IDepartmanDeposu departmanlar,
    KisiselVeriMaskeleyici maskeleyici,
    ILogger<OtomatikYonlendirici> log)
{
    public static readonly TimeSpan EnUzunSure = TimeSpan.FromSeconds(10);

    public async Task<Guid?> DepartmanBulAsync(string metin, CancellationToken iptal)
    {
        IReadOnlyList<Departman> aktifler = await departmanlar.ListeleAsync(sadeceAktif: true, iptal);
        if (aktifler.Count == 0)
        {
            return null;
        }
        using var sinir = CancellationTokenSource.CreateLinkedTokenSource(iptal);
        sinir.CancelAfter(EnUzunSure);
        try
        {
            YapayZekaAnalizi analiz = await yapayZeka.SikayetiAnalizEtAsync(maskeleyici.Maskele(metin.Trim()).Metin,
                aktifler.Select(d => d.Ad).ToList(), sinir.Token);
            return aktifler.FirstOrDefault(d =>
                string.Equals(d.Ad, analiz.DepartmanAdi?.Trim(), StringComparison.CurrentCultureIgnoreCase))?.Id;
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
