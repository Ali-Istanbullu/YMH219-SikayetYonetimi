using System.Net;
using SikayetYonetimi.Desktop.Core.Api;
using SikayetYonetimi.Desktop.Core.Oturum;

namespace SikayetYonetimi.UnitTests.Masaustu;

[TestClass]
public sealed class OturumYoneticisiTestleri
{
    private readonly string _ayarDosyasi = Path.Combine(Path.GetTempPath(), $"sikayet-ayar-{Guid.NewGuid():N}.json");
    private SahteSunucu _sunucu = null!;
    private SahteKasa _kasa = null!;
    private ApiIstemcisi _api = null!;
    private OturumYoneticisi _oturum = null!;

    [TestInitialize]
    public void Hazirla()
    {
        _sunucu = new SahteSunucu();
        _kasa = new SahteKasa();
        _api = new ApiIstemcisi(_sunucu);
        _oturum = new OturumYoneticisi(_api, _kasa, new AyarDeposu(_ayarDosyasi, new SahteGunlukcu()), new SahteGunlukcu());
    }

    [TestCleanup]
    public void Temizle()
    {
        _api.Dispose();
        File.Delete(_ayarDosyasi);
    }

    [TestMethod]
    public async Task Beni_hatirla_ile_anahtar_kasaya_adres_ve_eposta_ayarlara_yazilir()
    {
        _sunucu.Cevap("POST /api/v1/kimlik/giris", HttpStatusCode.OK, SahteSunucu.Oturum("e1", "y1"));
        await _oturum.GirisYapAsync("sunucu.test:7180", "mehmet@ornek.com", "Sifre.123", beniHatirla: true);

        Assert.AreEqual(new KayitliOturum("https://sunucu.test:7180/", "y1"), _kasa.Kayit);
        var ayarlar = new AyarDeposu(_ayarDosyasi, new SahteGunlukcu()).Oku();
        Assert.AreEqual("https://sunucu.test:7180/", ayarlar.SunucuAdresi);
        Assert.AreEqual("mehmet@ornek.com", ayarlar.Eposta);
        Assert.DoesNotContain("y1", File.ReadAllText(_ayarDosyasi), "Ayar dosyasina sir yazilmamali.");
    }

    [TestMethod]
    public async Task Hatirlanmiyorsa_eski_kayit_silinir()
    {
        _kasa.Kayit = new KayitliOturum("https://eski/", "eski");
        _sunucu.Cevap("POST /api/v1/kimlik/giris", HttpStatusCode.OK, SahteSunucu.Oturum("e1", "y1"));
        await _oturum.GirisYapAsync("https://sunucu.test", "mehmet@ornek.com", "Sifre.123", beniHatirla: false);
        Assert.IsNull(_kasa.Kayit);
    }

    [TestMethod]
    public async Task Hatirlanan_oturumda_her_yenilemede_yeni_anahtar_kasaya_yazilir()
    {
        _sunucu.Cevap("POST /api/v1/kimlik/giris", HttpStatusCode.OK, SahteSunucu.Oturum("e1", "y1"))
               .Cevap("GET /api/v1/calisanlar", HttpStatusCode.Unauthorized)
               .Cevap("GET /api/v1/calisanlar", HttpStatusCode.OK, Array.Empty<object>())
               .Cevap("POST /api/v1/kimlik/oturum-yenileme", HttpStatusCode.OK, SahteSunucu.Oturum("e2", "y2"));
        await _oturum.GirisYapAsync("https://sunucu.test", "mehmet@ornek.com", "Sifre.123", beniHatirla: true);
        await _api.CalisanlariListeleAsync();
        Assert.AreEqual("y2", _kasa.Kayit?.YenilemeAnahtari);
    }

    [TestMethod]
    public async Task Vatandas_masaustune_giremez_oturumu_kapatilir()
    {
        _sunucu.Cevap("POST /api/v1/kimlik/giris", HttpStatusCode.OK, SahteSunucu.Oturum("e1", "y1", rol: "Vatandas"))
               .Cevap("POST /api/v1/kimlik/cikis", HttpStatusCode.NoContent);
        ApiHatasi hata = await Assert.ThrowsExactlyAsync<ApiHatasi>(() =>
            _oturum.GirisYapAsync("https://sunucu.test", "ayse@ornek.com", "Sifre.123", beniHatirla: true));
        StringAssert.Contains(hata.Message, "web sitesini");
        Assert.IsNull(_kasa.Kayit);
        Assert.IsTrue(_sunucu.Istekler.Any(i => i.Anahtar == "POST /api/v1/kimlik/cikis"));
    }

    [TestMethod]
    public async Task Kayitli_oturumla_giris_basariliysa_kasadaki_anahtar_degisir()
    {
        _kasa.Kayit = new KayitliOturum("https://sunucu.test/", "y1");
        _sunucu.Cevap("POST /api/v1/kimlik/oturum-yenileme", HttpStatusCode.OK, SahteSunucu.Oturum("e2", "y2"));
        Assert.IsNotNull(await _oturum.KayitliOturumlaGirAsync());
        Assert.AreEqual("y2", _kasa.Kayit?.YenilemeAnahtari);
    }

    [TestMethod]
    public async Task Kayitli_anahtar_gecersizse_kayit_silinir()
    {
        _kasa.Kayit = new KayitliOturum("https://sunucu.test/", "y1");
        _sunucu.Cevap("POST /api/v1/kimlik/oturum-yenileme", HttpStatusCode.Unauthorized, SahteSunucu.Problem("Giriş yapılamadı"));
        Assert.IsNull(await _oturum.KayitliOturumlaGirAsync());
        Assert.IsNull(_kasa.Kayit);
    }

    [TestMethod]
    public async Task Sunucuya_ulasilamazsa_kayit_silinmez()
    {
        _kasa.Kayit = new KayitliOturum("https://sunucu.test/", "y1");
        _sunucu.AgHatasi = new HttpRequestException("kapali");
        await Assert.ThrowsExactlyAsync<ApiHatasi>(() => _oturum.KayitliOturumlaGirAsync());
        Assert.IsNotNull(_kasa.Kayit);
    }

    [TestMethod]
    [DataRow("sunucu.test", "https://sunucu.test/")]
    [DataRow("http://localhost:5180", "http://localhost:5180/")]
    [DataRow("  https://sunucu.test:7180/  ", "https://sunucu.test:7180/")]
    public void Adres_cozulur(string girilen, string beklenen) =>
        Assert.AreEqual(new Uri(beklenen), OturumYoneticisi.AdresCoz(girilen));

    [TestMethod]
    [DataRow("ftp://sunucu")]
    [DataRow("https://")]
    [DataRow("http://sunucu.ornek.com")]   // uzak sunucuya sifresiz baglanti (http) yok
    public void Gecersiz_adres_reddedilir(string girilen) =>
        Assert.ThrowsExactly<ApiHatasi>(() => OturumYoneticisi.AdresCoz(girilen));
}
