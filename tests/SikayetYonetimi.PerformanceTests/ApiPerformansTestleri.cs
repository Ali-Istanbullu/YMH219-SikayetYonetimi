using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using SikayetYonetimi.Contracts.Kimlik;
using SikayetYonetimi.Contracts.Ortak;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.SmokeTests;

namespace SikayetYonetimi.PerformanceTests;

[TestClass]
[TestCategory("Performance")]
public sealed class ApiPerformansTestleri
{
    // Kendi sunucusu: istek sinirlari olcumu kesmesin (bellekte sunucuda butun istekler ayni "IP"den gelir).
    private static ApiFabrikasi _api = null!;
    private static string _vatandasEposta = "";

    public TestContext TestContext { get; set; } = null!;

    [ClassInitialize]
    public static async Task HazirlaAsync(TestContext baglam)
    {
        _api = new ApiFabrikasi(kimlikDakikada: 100_000, ekAyarlar: new Dictionary<string, string>
        {
            ["IstekSiniri:GenelDakikada"] = "100000",
        });
        _ = _api.Server;
        (_vatandasEposta, _) = await Yardimci.VatandasAcAsync();
    }

    [ClassCleanup]
    public static async Task KapatAsync() => await _api.DisposeAsync();

    // Giris: sifre ozeti (PBKDF2) bilerek yavas; kaba kuvvete karsi. Kullanici bunu her oturumda bir kez bekler.
    [TestMethod]
    public async Task Giris()
    {
        HttpClient istemci = _api.Istemci();
        Olcum olcum = await Olcum.YapAsync("Giris", 20, async _ =>
        {
            HttpResponseMessage cevap = await istemci.PostAsJsonAsync("/api/v1/kimlik/giris",
                new GirisIstegi(_vatandasEposta, Yardimci.VatandasSifresi));
            Assert.AreEqual(HttpStatusCode.OK, cevap.StatusCode);
        });

        TestContext.WriteLine(olcum.ToString());
        Assert.IsLessThan(ESIK_GIRIS_P95_MS, olcum.P95);
    }

    // Sikayet olusturma (yapay zekasiz): dogrulama + maskeleme + veritabani + adminlere canli bildirim.
    [TestMethod]
    public async Task SikayetOlusturma()
    {
        (HttpClient vatandas, _) = await _api.GirisYapAsync(_vatandasEposta, Yardimci.VatandasSifresi);
        Olcum olcum = await Olcum.YapAsync("Sikayet olusturma", 50, async i =>
        {
            HttpResponseMessage cevap = await vatandas.PostAsJsonAsync("/api/v1/sikayetler", new SikayetOlusturIstegi(
                $"Performans sikayeti {i}", "Bu ay faturam iki kez kesildi, düzeltilmesini istiyorum. Telefon: 0555 111 22 33", null));
            Assert.AreEqual(HttpStatusCode.Created, cevap.StatusCode);
        });

        TestContext.WriteLine(olcum.ToString());
        Assert.IsLessThan(ESIK_OLUSTURMA_P95_MS, olcum.P95);
    }

    // Admin listesi (masaustunun ilk ekrani): veritabaninda en az 300 sikayet varken 20'lik sayfa + toplam sayi.
    [TestMethod]
    public async Task AdminListesi_DoluVeritabaninda()
    {
        (HttpClient vatandas, _) = await _api.GirisYapAsync(_vatandasEposta, Yardimci.VatandasSifresi);
        (HttpClient admin, _) = await _api.GirisYapAsync(ApiFabrikasi.AdminEposta, ApiFabrikasi.AdminSifre);
        int mevcut = (await admin.GetFromJsonAsync<SayfaDto<SikayetOzetiDto>>("/api/v1/sikayetler?sayfaBoyutu=1"))!.Toplam;
        for (int i = mevcut; i < 300; i++)
        {
            await Kontrol.BasariliAsync(await vatandas.PostAsJsonAsync("/api/v1/sikayetler",
                new SikayetOlusturIstegi($"Liste dolgusu {i}", "Liste performansi icin ornek sikayet metni.", null)));
        }

        int toplam = 0;
        Olcum olcum = await Olcum.YapAsync("Admin listesi (20'lik sayfa)", 30, async i =>
        {
            int sayfa = i < 0 ? 1 : i % 10 + 1;
            SayfaDto<SikayetOzetiDto> liste = (await admin.GetFromJsonAsync<SayfaDto<SikayetOzetiDto>>(
                $"/api/v1/sikayetler?sayfa={sayfa}&sayfaBoyutu=20"))!;
            Assert.HasCount(20, liste.Ogeler);
            toplam = liste.Toplam;
        });

        TestContext.WriteLine($"{olcum} - veritabaninda {toplam} sikayet");
        Assert.IsGreaterThanOrEqualTo(300, toplam);
        Assert.IsLessThan(ESIK_LISTE_P95_MS, olcum.P95);
    }

    // Ayni anda 20 vatandas istegi (liste): hepsi basarili mi, toplam ne kadar suruyor?
    [TestMethod]
    public async Task EszamanliYirmiIstek()
    {
        (HttpClient vatandas, _) = await _api.GirisYapAsync(_vatandasEposta, Yardimci.VatandasSifresi);
        await vatandas.GetAsync("/api/v1/sikayetler");   // isinma

        var sayac = Stopwatch.StartNew();
        HttpResponseMessage[] cevaplar = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(_ => vatandas.GetAsync("/api/v1/sikayetler?sayfaBoyutu=20")));
        sayac.Stop();

        TestContext.WriteLine($"Eszamanli 20 liste istegi: toplam {sayac.Elapsed.TotalMilliseconds:F1} ms");
        Assert.IsTrue(cevaplar.All(c => c.StatusCode == HttpStatusCode.OK));
        Assert.IsLessThan(ESIK_ESZAMANLI_TOPLAM_MS, sayac.Elapsed.TotalMilliseconds);
    }

    // Esikler olcumle kondu: p95'in yaklasik 10 kati (gelistirici bilgisayari bu kapsayicidan 2-4 kat yavas olabilir).
    // Olcum (14.12.2026, 2 cekirdekli Linux kapsayici, PostgreSQL 18 Docker'da, 3 calisma):
    //   giris p95 125-161 ms (medyan 91-103; PBKDF2 bilerek yavas), sikayet olusturma p95 4,7-8,7 ms,
    //   admin listesi (300 sikayet) p95 6,7-12,6 ms, eszamanli 20 istek toplam 117-156 ms.
    private const double ESIK_GIRIS_P95_MS = 1500;
    private const double ESIK_OLUSTURMA_P95_MS = 100;
    private const double ESIK_LISTE_P95_MS = 150;
    private const double ESIK_ESZAMANLI_TOPLAM_MS = 1500;
}
