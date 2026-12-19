using System.Net;
using System.Net.Http.Json;
using SikayetYonetimi.Contracts.Kimlik;
using SikayetYonetimi.Contracts.Ortak;
using SikayetYonetimi.Contracts.Sikayetler;

namespace SikayetYonetimi.SmokeTests;

[TestClass]
public sealed class GuvenlikTestleri
{
    [TestMethod]
    public async Task Giris_yapmadan_korumali_uclar_401()
    {
        HttpClient anonim = Ortam.Api.Istemci();
        foreach (string adres in new[] { "/api/v1/sikayetler", "/api/v1/departmanlar", "/api/v1/calisanlar", "/api/v1/istatistikler", "/api/v1/kimlik/ben" })
        {
            await Kontrol.ProblemAsync(await anonim.GetAsync(adres), HttpStatusCode.Unauthorized);
        }
    }

    [TestMethod]
    public async Task Vatandas_admin_uclarina_403_baskasinin_sikayetine_404()
    {
        (string birinci, _) = await Yardimci.VatandasAcAsync();
        (string ikinci, _) = await Yardimci.VatandasAcAsync();
        (HttpClient a, _) = await Ortam.Api.GirisYapAsync(birinci, Yardimci.VatandasSifresi);
        (HttpClient b, _) = await Ortam.Api.GirisYapAsync(ikinci, Yardimci.VatandasSifresi);

        await Kontrol.ProblemAsync(await a.GetAsync("/api/v1/calisanlar"), HttpStatusCode.Forbidden);
        await Kontrol.ProblemAsync(await a.GetAsync("/api/v1/istatistikler"), HttpStatusCode.Forbidden);
        await Kontrol.ProblemAsync(await a.GetAsync("/api/v1/istatistikler/rapor?baslangic=2026-01-01&bitis=2026-01-31"), HttpStatusCode.Forbidden);

        HttpResponseMessage olustur = await a.PostAsJsonAsync("/api/v1/sikayetler", new SikayetOlusturIstegi("Gizli şikayet", "Sadece ben görebilmeliyim.", null));
        Guid id = (await olustur.Content.ReadFromJsonAsync<OlusturulanKayitDto>())!.Id;
        await Kontrol.ProblemAsync(await b.GetAsync($"/api/v1/sikayetler/{id}"), HttpStatusCode.NotFound);
        Assert.AreEqual(0, (await b.GetFromJsonAsync<SayfaDto<SikayetOzetiDto>>("/api/v1/sikayetler"))!.Toplam);
    }

    [TestMethod]
    public async Task Sahte_uzantili_dosya_reddedilir()
    {
        (string eposta, _) = await Yardimci.VatandasAcAsync();
        (HttpClient vatandas, _) = await Ortam.Api.GirisYapAsync(eposta, Yardimci.VatandasSifresi);
        HttpResponseMessage olustur = await vatandas.PostAsJsonAsync("/api/v1/sikayetler", new SikayetOlusturIstegi("Ek denemesi", "Ek denemesi metni.", null));
        Guid id = (await olustur.Content.ReadFromJsonAsync<OlusturulanKayitDto>())!.Id;

        using var form = new MultipartFormDataContent { { new ByteArrayContent("MZ calistirilabilir"u8.ToArray()), "dosya", "resim.jpg" } };
        await Kontrol.ProblemAsync(await vatandas.PostAsync($"/api/v1/sikayetler/{id}/ekler", form), HttpStatusCode.Conflict);
    }

    // Ayri bir API ornegi, dusuk sinirla: kimlik uclarinda sinir asilinca 429 (Turkce ProblemDetails).
    [TestMethod]
    public async Task Kimlik_uclarinda_istek_siniri()
    {
        await using var api = new ApiFabrikasi(kimlikDakikada: 3);
        HttpClient istemci = api.Istemci();
        var istek = new GirisIstegi(Kontrol.YeniEposta("yok"), "Yanlis.Sifre1");
        for (int i = 0; i < 3; i++)
        {
            await Kontrol.ProblemAsync(await istemci.PostAsJsonAsync("/api/v1/kimlik/giris", istek), HttpStatusCode.Unauthorized);
        }
        var problem = await Kontrol.ProblemAsync(await istemci.PostAsJsonAsync("/api/v1/kimlik/giris", istek), HttpStatusCode.TooManyRequests);
        Assert.AreEqual("Çok fazla istek", problem.GetProperty("title").GetString());
    }

    [TestMethod]
    public async Task Saglik_ve_api_belgesi()
    {
        HttpClient istemci = Ortam.Api.Istemci();
        Assert.AreEqual("Healthy", await istemci.GetStringAsync("/saglik"));
        StringAssert.Contains(await istemci.GetStringAsync("/openapi/v1.json"), "/api/v1/sikayetler");
    }
}
