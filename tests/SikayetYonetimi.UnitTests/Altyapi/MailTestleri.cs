using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SikayetYonetimi.Application.Bildirimler;
using SikayetYonetimi.Infrastructure;
using SikayetYonetimi.Infrastructure.Mail;

namespace SikayetYonetimi.UnitTests.Altyapi;

[TestClass]
public sealed class MailTestleri
{
    private const string Anahtar = "xkeysib-gizli-anahtar-123";

    // Brevo yerine: istegi saklar, verilen cevabi ya da hatayi doner.
    private sealed class SahteBrevo(Func<HttpResponseMessage> cevap) : HttpMessageHandler
    {
        public HttpRequestMessage? Istek { get; private set; }
        public string Govde { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
        {
            Istek = istek;
            Govde = await istek.Content!.ReadAsStringAsync(iptal);
            return cevap();
        }
    }

    private static (BrevoMailGonderici Gonderici, SahteBrevo Sahte) Brevo(Func<HttpResponseMessage> cevap)
    {
        var sahte = new SahteBrevo(cevap);
        var ayarlar = new BrevoAyarlari { ApiAnahtari = Anahtar, GonderenAdres = "sikayet.yonetimi@gmail.com" };
        var istemci = new HttpClient(sahte) { BaseAddress = ayarlar.AdresTabani };
        return (new BrevoMailGonderici(istemci, Options.Create(ayarlar), NullLogger<BrevoMailGonderici>.Instance), sahte);
    }

    private static readonly MailMesaji Mesaj = new("vatandas@ornek.com", "Şikayet çözüldü", "düz", "<p>html</p>");

    [TestMethod]
    public async Task Brevo_dogru_istek_gonderilir_sadece_HTML_govde()
    {
        var (gonderici, sahte) = Brevo(() => new HttpResponseMessage(HttpStatusCode.Created)
        {
            Content = new StringContent("""{"messageId":"<1@relay>"}"""),
        });

        await gonderici.GonderAsync(Mesaj, CancellationToken.None);

        Assert.AreEqual(HttpMethod.Post, sahte.Istek!.Method);
        Assert.AreEqual("https://api.brevo.com/v3/smtp/email", sahte.Istek.RequestUri!.ToString());
        Assert.AreEqual(Anahtar, sahte.Istek.Headers.GetValues("api-key").Single());
        using JsonDocument json = JsonDocument.Parse(sahte.Govde);
        JsonElement kok = json.RootElement;
        Assert.AreEqual("sikayet.yonetimi@gmail.com", kok.GetProperty("sender").GetProperty("email").GetString());
        Assert.AreEqual("Şikayet Yönetim Sistemi", kok.GetProperty("sender").GetProperty("name").GetString());
        Assert.AreEqual("vatandas@ornek.com", kok.GetProperty("to")[0].GetProperty("email").GetString());
        Assert.AreEqual("Şikayet çözüldü", kok.GetProperty("subject").GetString());
        Assert.AreEqual("<p>html</p>", kok.GetProperty("htmlContent").GetString());
        Assert.IsFalse(kok.TryGetProperty("textContent", out _), "Brevo tek govde turu kabul ediyor");
    }

    [TestMethod]
    [DataRow(HttpStatusCode.Unauthorized, "Brevo API anahtarı geçersiz")]
    [DataRow(HttpStatusCode.TooManyRequests, "Brevo günlük gönderim sınırı doldu")]
    [DataRow(HttpStatusCode.BadRequest, "Brevo HTTP 400")]
    public async Task Brevo_hata_cevabi_MailGonderilemediHatasi_anahtar_sizmaz(HttpStatusCode durum, string beklenen)
    {
        var (gonderici, _) = Brevo(() => new HttpResponseMessage(durum)
        {
            Content = new StringContent("""{"code":"unauthorized","message":"Key not found"}"""),
        });

        var hata = await Assert.ThrowsExactlyAsync<MailGonderilemediHatasi>(() =>
            gonderici.GonderAsync(Mesaj, CancellationToken.None));

        StringAssert.Contains(hata.Message, beklenen);
        StringAssert.Contains(hata.InnerException!.Message, "Key not found");   // ayrinti loga
        Assert.DoesNotContain(Anahtar, hata.ToString(), "API anahtari hata/loga girmemeli");
        Assert.DoesNotContain("vatandas@ornek.com", hata.ToString(), "alici adresi hata/loga girmemeli");
    }

    [TestMethod]
    public async Task Brevo_baglanti_yok_MailGonderilemediHatasi()
    {
        var (gonderici, _) = Brevo(() => throw new HttpRequestException("ag yok"));

        var hata = await Assert.ThrowsExactlyAsync<MailGonderilemediHatasi>(() =>
            gonderici.GonderAsync(Mesaj, CancellationToken.None));

        StringAssert.Contains(hata.Message, "bağlanılamadı");
    }

    [TestMethod]
    public async Task MailServisi_kullanici_metni_HTMLe_kodlanir()
    {
        var gonderici = new SahteGonderici();
        var servis = new MailServisi(gonderici);

        await servis.NihaiCozumBildirAsync("v@ornek.com", "<script>x</script>", "satir1\nsatir2", CancellationToken.None);

        MailMesaji mesaj = gonderici.Gonderilenler.Single();
        StringAssert.Contains(mesaj.Html, "&lt;script&gt;");
        StringAssert.Contains(mesaj.Html, "satir1<br>satir2");
        Assert.AreEqual("v@ornek.com", mesaj.Alici);
    }

    [TestMethod]
    [DataRow(null, typeof(SmtpMailGonderici))]
    [DataRow("Smtp", typeof(SmtpMailGonderici))]
    [DataRow("Brevo", typeof(BrevoMailGonderici))]
    public void Saglayici_ayara_gore_secilir(string? saglayici, Type beklenen)
    {
        using ServiceProvider saglayiciKutusu = Kur(saglayici, Anahtar, "sikayet.yonetimi@gmail.com");
        using IServiceScope kapsam = saglayiciKutusu.CreateScope();

        Assert.IsInstanceOfType(kapsam.ServiceProvider.GetRequiredService<IMailGonderici>(), beklenen);
        Assert.IsInstanceOfType<MailServisi>(kapsam.ServiceProvider.GetRequiredService<IMailServisi>());
    }

    [TestMethod]
    [DataRow("", "sikayet.yonetimi@gmail.com", "Brevo:ApiAnahtari")]
    [DataRow(Anahtar, "adres-degil", "Brevo:GonderenAdres")]
    public void Brevo_eksik_ayar_aciklayici_hata(string anahtar, string adres, string beklenen)
    {
        using ServiceProvider saglayiciKutusu = Kur("Brevo", anahtar, adres);

        var hata = Assert.ThrowsExactly<OptionsValidationException>(() =>
            saglayiciKutusu.GetRequiredService<IOptions<BrevoAyarlari>>().Value);
        StringAssert.Contains(hata.Message, beklenen);
    }

    [TestMethod]
    public void Bilinmeyen_saglayici_baslangicta_hata() =>
        Assert.ThrowsExactly<InvalidOperationException>(() => Kur("Gmail", Anahtar, "a@b.com").Dispose());

    private static ServiceProvider Kur(string? saglayici, string anahtar, string adres)
    {
        var degerler = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Veritabani"] = "Host=localhost;Database=test;Username=test",
            ["Mail:Saglayici"] = saglayici,
            ["Brevo:ApiAnahtari"] = anahtar,
            ["Brevo:GonderenAdres"] = adres,
        };
        IConfiguration ayarlar = new ConfigurationBuilder().AddInMemoryCollection(degerler).Build();
        var servisler = new ServiceCollection();
        servisler.AddLogging();
        servisler.AltyapiKatmaniniEkle(ayarlar);
        return servisler.BuildServiceProvider();
    }

    private sealed class SahteGonderici : IMailGonderici
    {
        public List<MailMesaji> Gonderilenler { get; } = [];

        public Task GonderAsync(MailMesaji mesaj, CancellationToken iptal)
        {
            Gonderilenler.Add(mesaj);
            return Task.CompletedTask;
        }
    }
}
