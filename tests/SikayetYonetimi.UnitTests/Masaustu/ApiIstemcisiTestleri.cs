using System.Net;
using SikayetYonetimi.Contracts.Kimlik;
using SikayetYonetimi.Desktop.Core.Api;

namespace SikayetYonetimi.UnitTests.Masaustu;

[TestClass]
public sealed class ApiIstemcisiTestleri
{
    private SahteSunucu _sunucu = null!;
    private ApiIstemcisi _api = null!;

    [TestInitialize]
    public async Task Hazirla()
    {
        _sunucu = new SahteSunucu().Cevap("POST /api/v1/kimlik/giris", HttpStatusCode.OK, SahteSunucu.Oturum("e1", "y1"));
        _api = new ApiIstemcisi(_sunucu);
        _api.SunucuyuAyarla(new Uri("https://sunucu.test:7180/herhangi/yol"));
        await _api.GirisYapAsync("mehmet@ornek.com", "Sifre.123");
    }

    [TestCleanup]
    public void Temizle() => _api.Dispose();

    [TestMethod]
    public async Task Adres_kokune_indirgenir_ve_Bearer_gonderilir()
    {
        _sunucu.Cevap("GET /api/v1/istatistikler", HttpStatusCode.OK, new { toplamSikayet = 1, departmanlar = Array.Empty<object>() });
        await _api.IstatistikAsync();
        Assert.AreEqual(new Uri("https://sunucu.test:7180/"), _api.SunucuAdresi);
        Assert.AreEqual("Bearer e1", _sunucu.Istekler[^1].Yetki);
    }

    [TestMethod]
    public async Task Istekten_sonra_sunucu_degisebilir_istek_yeni_sunucuya_gider()
    {
        // Hata (15.12): yanlis adresle bir deneme sonrasi adres duzeltilince HttpClient.BaseAddress patliyordu.
        var adresler = new List<Uri>();
        using var api = new ApiIstemcisi(new AdresKaydedici(adresler));
        api.SunucuyuAyarla(new Uri("https://localhost:7180"));
        await Assert.ThrowsExactlyAsync<ApiHatasi>(() => api.GirisYapAsync("a@b.com", "x"));

        api.SunucuyuAyarla(new Uri("https://sikayet.test"));
        await Assert.ThrowsExactlyAsync<ApiHatasi>(() => api.GirisYapAsync("a@b.com", "x"));

        CollectionAssert.AreEqual(new[] { new Uri("https://localhost:7180/api/v1/kimlik/giris"), new Uri("https://sikayet.test/api/v1/kimlik/giris") },
            adresler);
    }

    private sealed class AdresKaydedici(List<Uri> adresler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
        {
            adresler.Add(istek.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
        }
    }

    [TestMethod]
    public async Task Sure_dolunca_yenilenir_istek_tekrarlanir_yeni_anahtar_bildirilir()
    {
        OturumDto? bildirilen = null;
        _api.OturumYenilendi += o => bildirilen = o;
        _sunucu.Cevap("GET /api/v1/calisanlar", HttpStatusCode.Unauthorized)
               .Cevap("GET /api/v1/calisanlar", HttpStatusCode.OK, Array.Empty<object>())
               .Cevap("POST /api/v1/kimlik/oturum-yenileme", HttpStatusCode.OK, SahteSunucu.Oturum("e2", "y2"));

        await _api.CalisanlariListeleAsync();

        Assert.AreEqual("y2", bildirilen?.YenilemeAnahtari);
        var yenileme = _sunucu.Istekler.Single(i => i.Anahtar.EndsWith("oturum-yenileme", StringComparison.Ordinal));
        StringAssert.Contains(yenileme.Govde, "\"yenilemeAnahtari\":\"y1\"");
        Assert.AreEqual("Bearer e2", _sunucu.Istekler[^1].Yetki);
    }

    [TestMethod]
    public async Task Ayni_anda_gelen_401ler_icin_tek_yenileme()
    {
        _sunucu.Cevap("GET /api/v1/calisanlar", HttpStatusCode.Unauthorized)
               .Cevap("GET /api/v1/calisanlar", HttpStatusCode.Unauthorized)
               .Cevap("GET /api/v1/calisanlar", HttpStatusCode.OK, Array.Empty<object>())
               .Cevap("POST /api/v1/kimlik/oturum-yenileme", HttpStatusCode.OK, SahteSunucu.Oturum("e2", "y2"));

        await Task.WhenAll(_api.CalisanlariListeleAsync(), _api.CalisanlariListeleAsync());

        Assert.AreEqual(1, _sunucu.Istekler.Count(i => i.Anahtar.EndsWith("oturum-yenileme", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task Yenileme_de_olmazsa_oturum_duser()
    {
        bool dustu = false;
        _api.OturumDustu += () => dustu = true;
        _sunucu.Cevap("GET /api/v1/calisanlar", HttpStatusCode.Unauthorized)
               .Cevap("POST /api/v1/kimlik/oturum-yenileme", HttpStatusCode.Unauthorized, SahteSunucu.Problem("Giriş yapılamadı"));

        ApiHatasi hata = await Assert.ThrowsExactlyAsync<ApiHatasi>(() => _api.CalisanlariListeleAsync());

        Assert.AreEqual(401, hata.Durum);
        Assert.IsTrue(dustu);
        Assert.IsNull(_api.Oturum);
    }

    [TestMethod]
    public async Task Yanlis_sifre_yenileme_tetiklemez_ve_Turkce_mesaj_doner()
    {
        _sunucu.Cevap("POST /api/v1/kimlik/giris", HttpStatusCode.Unauthorized, SahteSunucu.Problem("Giriş yapılamadı", "E-posta ya da şifre hatalı."));
        ApiHatasi hata = await Assert.ThrowsExactlyAsync<ApiHatasi>(() => _api.GirisYapAsync("x@ornek.com", "Yanlis.1"));
        Assert.AreEqual("E-posta ya da şifre hatalı.", hata.Message);
        Assert.AreEqual(0, _sunucu.Istekler.Count(i => i.Anahtar.EndsWith("oturum-yenileme", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task Alan_hatalari_tek_metinde_toplanir()
    {
        _sunucu.Cevap("POST /api/v1/departmanlar", HttpStatusCode.BadRequest,
            SahteSunucu.Problem("Geçersiz istek", "Girilen bilgilerde hata var.", new() { ["Ad"] = ["Departman adı boş olamaz."] }));
        ApiHatasi hata = await Assert.ThrowsExactlyAsync<ApiHatasi>(() => _api.DepartmanEkleAsync(" "));
        Assert.AreEqual("Departman adı boş olamaz.", hata.TumMesajlar);
    }

    [TestMethod]
    public async Task Ag_hatasi_durum_0_ve_anlasilir_mesaj()
    {
        _sunucu.AgHatasi = new HttpRequestException("Connection refused");
        ApiHatasi hata = await Assert.ThrowsExactlyAsync<ApiHatasi>(() => _api.IstatistikAsync());
        Assert.AreEqual(0, hata.Durum);
        StringAssert.Contains(hata.Message, "Sunucuya bağlanılamadı");
    }

    [TestMethod]
    public async Task Cikista_yenileme_anahtari_sunucuya_gider_ve_oturum_temizlenir()
    {
        _sunucu.Cevap("POST /api/v1/kimlik/cikis", HttpStatusCode.NoContent);
        await _api.CikisYapAsync();
        StringAssert.Contains(_sunucu.Istekler[^1].Govde, "y1");
        Assert.IsNull(_api.Oturum);
    }

    [TestMethod]
    public async Task Suresi_bitmek_uzere_anahtar_SignalR_icin_once_yenilenir()
    {
        _sunucu.Cevap("POST /api/v1/kimlik/giris", HttpStatusCode.OK, SahteSunucu.Oturum("eski", "y1", bitis: DateTimeOffset.UtcNow.AddSeconds(20)))
               .Cevap("POST /api/v1/kimlik/oturum-yenileme", HttpStatusCode.OK, SahteSunucu.Oturum("taze", "y2"));
        await _api.GirisYapAsync("mehmet@ornek.com", "Sifre.123");
        Assert.AreEqual("taze", await _api.GecerliErisimAnahtariAsync());
    }
}
