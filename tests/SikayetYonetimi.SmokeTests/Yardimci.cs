using System.Net.Http.Json;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.SmokeTests;

internal static class Yardimci
{
    public const string VatandasSifresi = "Guclu.Sifre1";

    // Kayit + maildeki baglantiyla dogrulama: giris yapabilir bir vatandas.
    public static async Task<(string Eposta, Guid Id)> VatandasAcAsync()
    {
        string eposta = Kontrol.YeniEposta("vatandas");
        HttpClient istemci = Ortam.Api.Istemci();
        await Kontrol.BasariliAsync(await istemci.PostAsJsonAsync("/api/v1/kimlik/kayit", new KayitIstegi("Test Vatandaş", eposta, VatandasSifresi)));
        (Guid id, string kod) = Posta.BaglantiCoz(await Ortam.Posta.BekleAsync(eposta, "doğrulayın"));
        await Kontrol.BasariliAsync(await istemci.PostAsJsonAsync("/api/v1/kimlik/eposta-dogrulama", new EpostaDogrulaIstegi(id, kod)));
        return (eposta, id);
    }
}
