using System.Net;
using System.Net.Http.Json;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.SmokeTests;

// Sunucuda (Render) calisma sekli: web sitesi API'den, vekil arkasinda gercek IP, guvenlik basliklari, veritabaninda ekler.
[TestClass]
public sealed class YayinTestleri
{
    [TestMethod]
    [DataRow("/")]
    [DataRow("/sikayetler/01a24679-6c95-756d-a731-f0fabcdba73a")]
    [DataRow("/eposta-dogrula?kullanici=x&kod=y")]
    public async Task Sayfa_adresleri_web_uygulamasini_doner(string adres)
    {
        HttpResponseMessage cevap = await Ortam.Api.Istemci().GetAsync(adres);
        Assert.AreEqual(HttpStatusCode.OK, cevap.StatusCode);
        Assert.AreEqual("text/html", cevap.Content.Headers.ContentType?.MediaType);
        StringAssert.Contains(await cevap.Content.ReadAsStringAsync(), "<div id=\"root\">");
        Assert.AreEqual("no-cache", cevap.Headers.CacheControl?.ToString());
    }

    // Varsayilan "giris gerekir": girissiz istekte bilinmeyen adres hakkinda bile bilgi verilmez (401); giris yapmis
    // kullanici icin bilinmeyen API adresi 404 ProblemDetails, web sayfasi DEGIL.
    [TestMethod]
    public async Task Bilinmeyen_API_adresi_web_sayfasi_degil()
    {
        await Kontrol.ProblemAsync(await Ortam.Api.Istemci().GetAsync("/api/v1/olmayan-uc"), HttpStatusCode.Unauthorized);
        (HttpClient admin, _) = await Ortam.Api.GirisYapAsync(ApiFabrikasi.AdminEposta, ApiFabrikasi.AdminSifre);
        await Kontrol.ProblemAsync(await admin.GetAsync("/api/v1/olmayan-uc"), HttpStatusCode.NotFound);
    }

    [TestMethod]
    public async Task Olmayan_dosya_web_sayfasina_dusmez()
    {
        HttpResponseMessage cevap = await Ortam.Api.Istemci().GetAsync("/assets/olmayan-xyz.js");
        Assert.AreNotEqual(HttpStatusCode.OK, cevap.StatusCode);
        Assert.AreNotEqual("text/html", cevap.Content.Headers.ContentType?.MediaType);
    }

    [TestMethod]
    public async Task Ozetli_dosyalar_uzun_sure_onbellekte()
    {
        HttpResponseMessage cevap = await Ortam.Api.Istemci().GetAsync("/assets/uygulama-abc123.js");
        Assert.AreEqual(HttpStatusCode.OK, cevap.StatusCode);
        StringAssert.Contains(cevap.Headers.CacheControl?.ToString(), "immutable");
    }

    [TestMethod]
    public async Task Uretimde_guvenlik_basliklari_var_gelistirme_araclari_kapali()
    {
        await using var uretim = new ApiFabrikasi(1000, ortam: "Production");
        HttpResponseMessage cevap = await uretim.Istemci().GetAsync("/");
        StringAssert.Contains(cevap.Headers.GetValues("Content-Security-Policy").Single(), "default-src 'self'");
        Assert.AreEqual("DENY", cevap.Headers.GetValues("X-Frame-Options").Single());
        Assert.AreEqual("no-referrer", cevap.Headers.GetValues("Referrer-Policy").Single());
        // (HSTS basligi localhost'a gonderilmez; ASP.NET Core varsayilani. Gercek alan adinda gelir.)
        // Scalar ve OpenAPI sadece gelistirmede; uretimde bu adresler yok (girissiz 401, bilgi yok).
        HttpResponseMessage belge = await uretim.Istemci().GetAsync("/openapi/v1.json");
        Assert.AreNotEqual(HttpStatusCode.OK, belge.StatusCode);
    }

    // Vekil arkasinda istek siniri istemci IP'sine gore: bir IP'nin siniri digerini etkilemez.
    [TestMethod]
    public async Task Vekil_arkasinda_istek_siniri_gercek_IPye_gore()
    {
        await using var api = new ApiFabrikasi(2, ekAyarlar: new Dictionary<string, string> { ["Sunucu:VekilArkasinda"] = "true" });
        HttpClient istemci = api.Istemci();
        var istek = new GirisIstegi(Kontrol.YeniEposta("vekil"), "Yanlis.Sifre1");

        async Task<HttpStatusCode> DeneAsync(string ip)
        {
            using var mesaj = new HttpRequestMessage(HttpMethod.Post, "/api/v1/kimlik/giris") { Content = JsonContent.Create(istek) };
            mesaj.Headers.Add("X-Forwarded-For", ip);
            mesaj.Headers.Add("X-Forwarded-Proto", "https");
            return (await istemci.SendAsync(mesaj)).StatusCode;
        }

        Assert.AreEqual(HttpStatusCode.Unauthorized, await DeneAsync("203.0.113.1"));
        Assert.AreEqual(HttpStatusCode.Unauthorized, await DeneAsync("203.0.113.1"));
        Assert.AreEqual(HttpStatusCode.TooManyRequests, await DeneAsync("203.0.113.1"));
        Assert.AreEqual(HttpStatusCode.Unauthorized, await DeneAsync("203.0.113.2"), "Baska IP etkilenmemeli.");
        // Istemcinin soldan ekledigi sahte IP dikkate alinmaz (en sagdaki, vekilin ekledigi kullanilir).
        Assert.AreEqual(HttpStatusCode.TooManyRequests, await DeneAsync("198.51.100.9, 203.0.113.1"));
    }

    [TestMethod]
    public async Task Varsayilan_giris_gerekir_herkese_acik_uclar_acik()
    {
        HttpClient anonim = Ortam.Api.Istemci();
        Assert.AreEqual(HttpStatusCode.OK, (await anonim.GetAsync("/saglik")).StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, (await anonim.GetAsync("/giris")).StatusCode);
        await Kontrol.ProblemAsync(await anonim.GetAsync("/api/v1/kimlik/ben"), HttpStatusCode.Unauthorized);
        // Gecersiz/uydurma JWT reddedilir.
        anonim.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",
            "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIiwicm9sZSI6IkFkbWluIn0.sahte-imza");
        await Kontrol.ProblemAsync(await anonim.GetAsync("/api/v1/calisanlar"), HttpStatusCode.Unauthorized);
    }
}
