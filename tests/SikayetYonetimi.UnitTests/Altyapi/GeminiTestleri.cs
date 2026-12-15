using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SikayetYonetimi.Application.YapayZeka;
using SikayetYonetimi.Domain.Sikayetler;
using SikayetYonetimi.Infrastructure;
using SikayetYonetimi.Infrastructure.YapayZeka;

namespace SikayetYonetimi.UnitTests.Altyapi;

[TestClass]
public sealed class GeminiTestleri
{
    private const string Anahtar = "AIza-gizli-test-anahtari";
    private static readonly string[] Departmanlar = ["Müşteri Hizmetleri", "Faturalandırma", "Teknik Destek"];

    private sealed class SahteGemini(Func<HttpResponseMessage> cevap) : HttpMessageHandler
    {
        public HttpRequestMessage? Istek { get; private set; }
        public List<string> Adresler { get; } = [];
        public string Govde { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
        {
            Istek = istek;
            Adresler.Add(istek.RequestUri!.AbsolutePath);
            Govde = await istek.Content!.ReadAsStringAsync(iptal);
            return cevap();
        }
    }

    // Gemini zarfi: modelin JSON cevabi candidates[0].content.parts[].text icinde METIN olarak gelir.
    private static HttpResponseMessage Zarf(string modelJson, string bitis = "STOP") => new(HttpStatusCode.OK)
    {
        Content = new StringContent(JsonSerializer.Serialize(new
        {
            candidates = new[] { new { content = new { role = "model", parts = new[] { new { text = modelJson } } }, finishReason = bitis } },
        })),
    };

    private static (GeminiYapayZekaServisi Servis, SahteGemini Sahte) Kur(Func<HttpResponseMessage> cevap)
    {
        var sahte = new SahteGemini(cevap);
        var ayarlar = new YapayZekaAyarlari { Saglayici = "Gemini", ApiAnahtari = Anahtar };
        var istemci = new HttpClient(sahte) { BaseAddress = ayarlar.AdresTabani };
        return (new GeminiYapayZekaServisi(istemci, Options.Create(ayarlar), NullLogger<GeminiYapayZekaServisi>.Instance), sahte);
    }

    [TestMethod]
    public async Task Istek_dogru_adres_anahtar_basligi_talimat_ve_JSON_semasi()
    {
        var (servis, sahte) = Kur(() => Zarf("""{"duzeltilmisMetin":"x","duygu":"Notr","departman":"Yok","otoCozum":""}"""));

        await servis.SikayetiAnalizEtAsync("Faturam [TELEFON_1] iki kez kesildi", Departmanlar, CancellationToken.None);

        Assert.AreEqual(HttpMethod.Post, sahte.Istek!.Method);
        Assert.AreEqual("https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent",
            sahte.Istek.RequestUri!.ToString());
        Assert.AreEqual(Anahtar, sahte.Istek.Headers.GetValues("x-goog-api-key").Single());
        Assert.DoesNotContain(Anahtar, sahte.Istek.RequestUri.ToString(), "anahtar adreste degil baslikta olmali");
        using JsonDocument json = JsonDocument.Parse(sahte.Govde);
        JsonElement kok = json.RootElement;
        StringAssert.Contains(kok.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString(),
            "varsa UYGULAMA");
        string istem = kok.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString()!;
        StringAssert.Contains(istem, "<sikayet>\nFaturam [TELEFON_1] iki kez kesildi\n</sikayet>");
        StringAssert.Contains(istem, "Teknik Destek");
        JsonElement ayar = kok.GetProperty("generationConfig");
        Assert.AreEqual("application/json", ayar.GetProperty("responseMimeType").GetString());
        JsonElement ozellikler = ayar.GetProperty("responseJsonSchema").GetProperty("properties");
        CollectionAssert.AreEqual(new[] { "Olumlu", "Notr", "Olumsuz", "Kizgin" },
            ozellikler.GetProperty("duygu").GetProperty("enum").EnumerateArray().Select(e => e.GetString()).ToArray());
        CollectionAssert.AreEqual(new[] { "Müşteri Hizmetleri", "Faturalandırma", "Teknik Destek", "Yok" },
            ozellikler.GetProperty("departman").GetProperty("enum").EnumerateArray().Select(e => e.GetString()).ToArray());
    }

    [TestMethod]
    public async Task Kizgin_sikayet_duzeltilmis_metin_departman_ve_oto_cozum_okunur()
    {
        var (servis, _) = Kur(() => Zarf("""
            {"duzeltilmisMetin":"Modemim sürekli bağlantıyı kesiyor, bu durum kabul edilemez.","duygu":"Kizgin",
             "departman":"Teknik Destek","otoCozum":"Modeminizi 30 saniye kapatıp yeniden açmayı deneyebilirsiniz."}
            """));

        YapayZekaAnalizi analiz = await servis.SikayetiAnalizEtAsync("MODEM SURKELI KOPUYO REZALET!!!", Departmanlar, default);

        Assert.AreEqual(Duygu.Kizgin, analiz.Duygu);
        Assert.AreEqual("Teknik Destek", analiz.DepartmanAdi);
        StringAssert.StartsWith(analiz.DuzeltilmisMetin, "Modemim sürekli");
        StringAssert.Contains(analiz.OtoCozum, "yeniden açmayı");
    }

    [TestMethod]
    [DataRow("Uydurma Birim")]
    [DataRow("Yok")]
    public async Task Listede_olmayan_departman_ve_bos_oto_cozum_null_olur(string departman)
    {
        var (servis, _) = Kur(() => Zarf($$"""{"duzeltilmisMetin":"Metin.","duygu":"Olumsuz","departman":"{{departman}}","otoCozum":""}"""));

        YapayZekaAnalizi analiz = await servis.SikayetiAnalizEtAsync("metin", Departmanlar, default);

        Assert.IsNull(analiz.DepartmanAdi);
        Assert.IsNull(analiz.OtoCozum);
    }

    [TestMethod]
    public async Task Dusunme_parcalari_atlanir_cok_parcali_cevap_birlestirilir()
    {
        var (servis, _) = Kur(() => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""
                {"candidates":[{"finishReason":"STOP","content":{"parts":[
                  {"text":"once dusundum...","thought":true},
                  {"text":"{\"duzeltilmisMetin\":\"Merhaba.\",\"duygu\":"},
                  {"text":"\"Olumlu\",\"departman\":null,\"otoCozum\":null}"}]}}]}
                """),
        });

        YapayZekaAnalizi analiz = await servis.SikayetiAnalizEtAsync("merhaba", Departmanlar, default);

        Assert.AreEqual(Duygu.Olumlu, analiz.Duygu);
        Assert.AreEqual("Merhaba.", analiz.DuzeltilmisMetin);
    }

    [TestMethod]
    [DataRow("""{"duzeltilmisMetin":"x","duygu":"Sinirli","departman":"Yok","otoCozum":""}""", "STOP")]
    [DataRow("""{"duzeltilmisMetin":"","duygu":"Notr","departman":"Yok","otoCozum":""}""", "STOP")]
    [DataRow("bu json degil", "STOP")]
    [DataRow("""{"duzeltilmisMetin":"x","duygu":"Notr","departman":"Yok","otoCozum":""}""", "SAFETY")]
    [DataRow("""{"duzeltilmisMetin":"x","duygu":"Notr","departman":"Yok","otoCozum":""}""", "MAX_TOKENS")]
    public async Task Gecersiz_ya_da_yarim_cevap_kullanilmaz(string modelJson, string bitis)
    {
        var (servis, _) = Kur(() => Zarf(modelJson, bitis));

        var hata = await Assert.ThrowsExactlyAsync<YapayZekaKullanilamiyorHatasi>(() =>
            servis.SikayetiAnalizEtAsync("metin", Departmanlar, default));
        StringAssert.Contains(hata.Message, "anlaşılamayan bir cevap");
    }

    [TestMethod]
    public async Task Engellenen_istem_kullanilmaz()
    {
        var (servis, _) = Kur(() => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"promptFeedback":{"blockReason":"SAFETY"}}"""),
        });

        await Assert.ThrowsExactlyAsync<YapayZekaKullanilamiyorHatasi>(() =>
            servis.SikayetiAnalizEtAsync("metin", Departmanlar, default));
    }

    [TestMethod]
    [DataRow(HttpStatusCode.TooManyRequests, "kullanım sınırı doldu")]
    [DataRow(HttpStatusCode.Forbidden, "ayarlarında sorun var")]
    [DataRow(HttpStatusCode.BadRequest, "ayarlarında sorun var")]
    [DataRow(HttpStatusCode.ServiceUnavailable, "hata veriyor")]
    public async Task HTTP_hatasi_kullanilamiyor_anahtar_sizmaz(HttpStatusCode durum, string beklenen)
    {
        var (servis, _) = Kur(() => new HttpResponseMessage(durum)
        {
            Content = new StringContent("""{"error":{"code":429,"message":"Resource exhausted","status":"RESOURCE_EXHAUSTED"}}"""),
        });

        var hata = await Assert.ThrowsExactlyAsync<YapayZekaKullanilamiyorHatasi>(() =>
            servis.SikayetiAnalizEtAsync("metin", Departmanlar, default));

        StringAssert.Contains(hata.Message, beklenen);
        StringAssert.Contains(hata.InnerException!.Message, "RESOURCE_EXHAUSTED");   // ayrinti loga
        Assert.DoesNotContain(Anahtar, hata.ToString());
    }

    [TestMethod]
    public async Task Asil_model_yogunsa_yedek_model_denenir()
    {
        int sayi = 0;
        var (servis, sahte) = Kur(() => ++sayi == 1
            ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { Content = new StringContent("""{"error":{"status":"UNAVAILABLE"}}""") }
            : Zarf("""{"duzeltilmisMetin":"x","duygu":"Notr","departman":"Yok","otoCozum":""}"""));

        await servis.SikayetiAnalizEtAsync("metin", Departmanlar, default);

        CollectionAssert.AreEqual(new[]
        {
            "/v1beta/models/gemini-3.5-flash-lite:generateContent",
            "/v1beta/models/gemini-3.8-flash:generateContent",
        }, sahte.Adresler);
    }

    [TestMethod]
    public async Task Kota_dolunca_yedek_denenmez()
    {
        var (servis, sahte) = Kur(() => new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Content = new StringContent("{}") });

        await Assert.ThrowsExactlyAsync<YapayZekaKullanilamiyorHatasi>(() => servis.SikayetiAnalizEtAsync("metin", Departmanlar, default));
        Assert.HasCount(1, sahte.Adresler);
    }

    [TestMethod]
    public async Task Baglanti_yok_kullanilamiyor()
    {
        var (servis, _) = Kur(() => throw new HttpRequestException("ag yok"));

        var hata = await Assert.ThrowsExactlyAsync<YapayZekaKullanilamiyorHatasi>(() =>
            servis.KurumsalDileCevirAsync("taslak", default));
        StringAssert.Contains(hata.Message, "bağlanılamadı");
    }

    [TestMethod]
    public async Task Kurumsal_dile_ceviri_metni_doner_taslak_etiket_icinde_gider()
    {
        var (servis, sahte) = Kur(() => Zarf("""{"metin":"Sayın vatandaşımız, talebiniz incelenmektedir."}"""));

        string sonuc = await servis.KurumsalDileCevirAsync("bakıyoz abi", default);

        Assert.AreEqual("Sayın vatandaşımız, talebiniz incelenmektedir.", sonuc);
        using JsonDocument json = JsonDocument.Parse(sahte.Govde);
        Assert.AreEqual("<taslak>\nbakıyoz abi\n</taslak>",
            json.RootElement.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString());
    }

    [TestMethod]
    public void DI_Gemini_secilir_anahtarsiz_baslamaz()
    {
        using ServiceProvider anahtarli = Kur("Gemini", Anahtar);
        using (IServiceScope kapsam = anahtarli.CreateScope())
        {
            Assert.IsInstanceOfType<GeminiYapayZekaServisi>(kapsam.ServiceProvider.GetRequiredService<IYapayZekaServisi>());
        }

        using ServiceProvider anahtarsiz = Kur("Gemini", "");
        var hata = Assert.ThrowsExactly<OptionsValidationException>(() =>
            anahtarsiz.GetRequiredService<IOptions<YapayZekaAyarlari>>().Value);
        StringAssert.Contains(hata.Message, "YapayZeka:ApiAnahtari");

        using ServiceProvider kapali = Kur("Yok", "");
        Assert.IsInstanceOfType<KapaliYapayZekaServisi>(kapali.GetRequiredService<IYapayZekaServisi>());
    }

    private static ServiceProvider Kur(string saglayici, string anahtar)
    {
        IConfiguration ayarlar = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Veritabani"] = "Host=localhost;Database=test;Username=test",
            ["YapayZeka:Saglayici"] = saglayici,
            ["YapayZeka:ApiAnahtari"] = anahtar,
        }).Build();
        var servisler = new ServiceCollection();
        servisler.AddLogging();
        servisler.AltyapiKatmaniniEkle(ayarlar);
        return servisler.BuildServiceProvider();
    }
}
