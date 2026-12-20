using System.Net;
using SikayetYonetimi.Contracts.Bildirimler;
using SikayetYonetimi.Contracts.Istatistik;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Desktop.Core.Api;
using SikayetYonetimi.Desktop.Core.GorunumModelleri;
using SikayetYonetimi.Desktop.Core.Oturum;

namespace SikayetYonetimi.UnitTests.Masaustu;

[TestClass]
public sealed class GorunumModeliTestleri
{
    private readonly string _ayarDosyasi = Path.Combine(Path.GetTempPath(), $"sikayet-ayar-{Guid.NewGuid():N}.json");
    private SahteSunucu _sunucu = null!;
    private ApiIstemcisi _api = null!;
    private OturumYoneticisi _oturum = null!;
    private AyarDeposu _ayarlar = null!;
    private static readonly Guid SikayetId = Guid.NewGuid();
    private static readonly Guid Hedef = Guid.NewGuid();

    [TestInitialize]
    public void Hazirla()
    {
        _sunucu = new SahteSunucu();
        _api = new ApiIstemcisi(_sunucu);
        _ayarlar = new AyarDeposu(_ayarDosyasi, new SahteGunlukcu());
        _oturum = new OturumYoneticisi(_api, new SahteKasa(), _ayarlar, new SahteGunlukcu());
    }

    [TestCleanup]
    public void Temizle()
    {
        _api.Dispose();
        File.Delete(_ayarDosyasi);
    }

    private async Task GirisAsync(string rol)
    {
        _sunucu.Cevap("POST /api/v1/kimlik/giris", HttpStatusCode.OK, SahteSunucu.Oturum("e1", "y1", rol));
        await _oturum.GirisYapAsync("https://sunucu.test", "x@ornek.com", "Sifre.123", false);
    }

    private static SikayetDetayDto Detay(string durum, params MesajDto[] mesajlar) => new(SikayetId, Guid.NewGuid(), "İnternet", "metin", "metin",
        durum, "Normal", null, Guid.NewGuid(), "Teknik Destek", null, false, null, DateTimeOffset.UtcNow, null, mesajlar, [], []);

    // ---------------- Giris ----------------

    [TestMethod]
    public async Task Giris_bos_alanlarda_sunucuya_gitmez()
    {
        var vm = new GirisGorunumModeli(_oturum, _ayarlar) { Eposta = "", Sifre = "" };
        Assert.IsFalse(await vm.GirisYapAsync());
        Assert.IsNotNull(vm.Hata);
        Assert.IsEmpty(_sunucu.Istekler);
    }

    [TestMethod]
    public async Task Giris_hatasi_ekranda_gorunur_sifre_silinir()
    {
        _sunucu.Cevap("POST /api/v1/kimlik/giris", HttpStatusCode.Unauthorized, SahteSunucu.Problem("Giriş yapılamadı", "E-posta ya da şifre hatalı."));
        var vm = new GirisGorunumModeli(_oturum, _ayarlar) { SunucuAdresi = "https://sunucu.test", Eposta = "x@ornek.com", Sifre = "Yanlis.1" };
        Assert.IsFalse(await vm.GirisYapAsync());
        Assert.AreEqual("E-posta ya da şifre hatalı.", vm.Hata);
        Assert.AreEqual("", vm.Sifre);
        Assert.IsFalse(vm.Mesgul);
    }

    [TestMethod]
    public async Task Giris_ekrani_son_sunucu_ve_epostayi_hatirlar()
    {
        await GirisAsync("Admin");
        var vm = new GirisGorunumModeli(_oturum, _ayarlar);
        Assert.AreEqual("https://sunucu.test", vm.SunucuAdresi);
        Assert.AreEqual("x@ornek.com", vm.Eposta);
    }

    // ---------------- Biletler ----------------

    [TestMethod]
    public async Task Yonlendirilmemis_kuyrugu_sabit_filtreyle_yuklenir()
    {
        await GirisAsync("Admin");
        _sunucu.Cevap("GET /api/v1/sikayetler?sayfa=1&sayfaBoyutu=50&durum=Yonlendirilmemis", HttpStatusCode.OK, new SayfaDto<SikayetOzetiDto>(
            [new SikayetOzetiDto(SikayetId, "Fatura", "Yonlendirilmemis", "Yuksek", null, null, DateTimeOffset.UtcNow, null)], 1, 50, 1));
        var vm = new BiletlerGorunumModeli(_api) { YonlendirilmemisKuyrugu = true };

        Assert.IsTrue(await vm.YukleAsync());

        BiletSatiri satir = vm.Biletler.Single();
        Assert.AreEqual("Yönlendirilmemiş", satir.Durum);
        Assert.AreEqual("Yüksek", satir.Oncelik);
        Assert.AreEqual("—", satir.Departman);
        Assert.AreEqual("Sayfa 1 / 1 — 1 bilet", vm.SayfaBilgisi);
    }

    // ---------------- Bilet detayi ----------------

    [TestMethod]
    public async Task Calisan_kurumsal_onizlemeyi_kullanip_nihai_cozum_gonderir()
    {
        await GirisAsync("Calisan");
        _sunucu.Cevap($"GET /api/v1/sikayetler/{SikayetId}", HttpStatusCode.OK, Detay("Departmanda"))
               .Cevap("GET /api/v1/departmanlar?sadeceAktif=true", HttpStatusCode.OK, Array.Empty<object>())
               .Cevap("POST /api/v1/kurumsal-dil-cevirileri", HttpStatusCode.OK, new { metin = "Sayın vatandaşımız, arıza giderilmiştir." })
               .Cevap($"POST /api/v1/sikayetler/{SikayetId}/nihai-cozum", HttpStatusCode.NoContent);
        var vm = new BiletDetayGorunumModeli(_api, _oturum);
        await vm.YukleAsync(SikayetId);
        Assert.IsTrue(vm.CevapYazabilir);
        Assert.IsFalse(vm.AtayabilirMi);

        vm.Cevap = "ariza duzeldi";
        await vm.KurumsalDileCevirAsync();
        Assert.AreEqual("ariza duzeldi", vm.Cevap, "Onizleme kendiliginden cevabin yerine gecmez.");
        vm.OnizlemeyiKullan();
        Assert.IsTrue(await vm.NihaiCozumGonderAsync());

        string govde = _sunucu.Istekler.Single(i => i.Anahtar.EndsWith("nihai-cozum", StringComparison.Ordinal)).Govde!;
        Assert.AreEqual("Sayın vatandaşımız, arıza giderilmiştir.", System.Text.Json.JsonDocument.Parse(govde).RootElement.GetProperty("metin").GetString());
        Assert.AreEqual("", vm.Cevap);
        Assert.IsNull(vm.KurumsalOnizleme);
    }

    [TestMethod]
    public async Task Aktarma_sebepsiz_ve_departmansiz_gonderilmez()
    {
        await GirisAsync("Calisan");
        _sunucu.Cevap($"GET /api/v1/sikayetler/{SikayetId}", HttpStatusCode.OK, Detay("Departmanda"))
               .Cevap("GET /api/v1/departmanlar?sadeceAktif=true", HttpStatusCode.OK, Array.Empty<object>());
        var vm = new BiletDetayGorunumModeli(_api, _oturum);
        await vm.YukleAsync(SikayetId);

        Assert.IsFalse(await vm.AktarAsync());
        Assert.AreEqual("Aktarılacak departmanı seçin.", vm.Hata);
        vm.SeciliDepartmanId = Hedef;
        Assert.IsFalse(await vm.AktarAsync());
        Assert.AreEqual("Aktarma sebebini yazın.", vm.Hata);
        Assert.IsFalse(_sunucu.Istekler.Any(i => i.Anahtar.EndsWith("aktarim", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task Admin_yonlendirilmemisi_atayabilir_cevap_yazamaz()
    {
        await GirisAsync("Admin");
        _sunucu.Cevap($"GET /api/v1/sikayetler/{SikayetId}", HttpStatusCode.OK, Detay("Yonlendirilmemis"))
               .Cevap("GET /api/v1/departmanlar?sadeceAktif=true", HttpStatusCode.OK, Array.Empty<object>())
               .Cevap($"PUT /api/v1/sikayetler/{SikayetId}/departman", HttpStatusCode.NoContent);
        var vm = new BiletDetayGorunumModeli(_api, _oturum) ;
        await vm.YukleAsync(SikayetId);
        Assert.IsTrue(vm.AtayabilirMi);
        Assert.IsFalse(vm.CevapYazabilir);

        vm.SeciliDepartmanId = Hedef;
        Assert.IsTrue(await vm.DepartmanaAtaAsync());
        StringAssert.Contains(_sunucu.Istekler.Single(i => i.Anahtar.StartsWith("PUT", StringComparison.Ordinal)).Govde, Hedef.ToString());
    }

    [TestMethod]
    public async Task Sunucu_kurali_hatasi_ekranda_gorunur()
    {
        await GirisAsync("Calisan");
        _sunucu.Cevap($"GET /api/v1/sikayetler/{SikayetId}", HttpStatusCode.OK, Detay("Departmanda"))
               .Cevap("GET /api/v1/departmanlar?sadeceAktif=true", HttpStatusCode.OK, Array.Empty<object>())
               .Cevap($"POST /api/v1/sikayetler/{SikayetId}/mesajlar", HttpStatusCode.Conflict,
                   SahteSunucu.Problem("İşlem yapılamadı", "Sadece departmandaki açık bir şikayete mesaj yazılabilir."));
        var vm = new BiletDetayGorunumModeli(_api, _oturum);
        await vm.YukleAsync(SikayetId);
        vm.Cevap = "merhaba";
        Assert.IsFalse(await vm.MesajGonderAsync());
        Assert.AreEqual("Sadece departmandaki açık bir şikayete mesaj yazılabilir.", vm.Hata);
        Assert.AreEqual("merhaba", vm.Cevap, "Gonderilemeyen cevap silinmez.");
    }

    // ---------------- Ana pencere ----------------

    [TestMethod]
    public async Task Canli_bildirimler_basliklariyla_iletilir()
    {
        await GirisAsync("Admin");
        var canli = new SahteCanliBildirim();
        var vm = new AnaGorunumModeli(_oturum, canli);
        var gelenler = new List<string>();
        vm.YeniBildirim += (b, baslik) => gelenler.Add($"{baslik}: {b.Baslik}");
        await vm.BaslatAsync(CancellationToken.None);

        canli.YonlendirilmemisGonder(new SikayetBildirimiDto(SikayetId, "Fatura", null));
        canli.DepartmanaDusur(new SikayetBildirimiDto(SikayetId, "İnternet", "Yuksek"));

        Assert.IsTrue(canli.Basladi);
        CollectionAssert.AreEqual(new[] { "Yönlendirilmemiş yeni şikayet: Fatura", "Departmanınıza yeni şikayet: İnternet" }, gelenler);
        StringAssert.StartsWith(vm.Baslik, "Şikayet Yönetimi — Yönetici");
    }

    // ---------------- Istatistik PDF raporu ----------------

    [TestMethod]
    public async Task Rapor_secilen_donemle_istenir_dosya_adi_doneme_gore()
    {
        await GirisAsync("Admin");
        _sunucu.Cevap("GET /api/v1/istatistikler/rapor?baslangic=2026-12-01&bitis=2026-12-17", HttpStatusCode.OK, "pdf");
        var vm = new IstatistikGorunumModeli(_api) { RaporBaslangic = new DateTime(2026, 12, 1, 15, 30, 0), RaporBitis = new DateTime(2026, 12, 17) };

        byte[]? pdf = await vm.RaporIndirAsync();

        Assert.IsNotNull(pdf);
        Assert.AreEqual("sikayet-raporu-20261201-20261217.pdf", vm.RaporDosyaAdi);
        Assert.IsNull(vm.Hata);
    }

    [TestMethod]
    public async Task Rapor_sunucu_tarih_hatasi_verirse_ekranda_gorunur_dosya_yok()
    {
        await GirisAsync("Admin");
        _sunucu.Cevap("GET /api/v1/istatistikler/rapor?baslangic=2026-12-10&bitis=2026-12-01", HttpStatusCode.BadRequest,
            SahteSunucu.Problem("Girilen bilgilerde hata var.", null,
                new() { ["Bitis"] = ["Bitiş tarihi başlangıç tarihinden önce olamaz."] }));
        var vm = new IstatistikGorunumModeli(_api) { RaporBaslangic = new DateTime(2026, 12, 10), RaporBitis = new DateTime(2026, 12, 1) };

        Assert.IsNull(await vm.RaporIndirAsync());
        StringAssert.Contains(vm.Hata, "Bitiş tarihi başlangıç tarihinden önce olamaz.");
    }

    // ---------------- Istatistik grafigi ----------------

    [TestMethod]
    [DataRow(0, 1)]
    [DataRow(2, 1)]
    [DataRow(8, 1)]
    [DataRow(9, 2)]
    [DataRow(100, 13)]
    public async Task Eksen_adimi_tam_sayi_ve_en_cok_sekiz_cizgi(int enBuyuk, int beklenen)
    {
        await GirisAsync("Admin");
        _sunucu.Cevap("GET /api/v1/istatistikler", HttpStatusCode.OK, new IstatistikDto(enBuyuk, 0, 0, 0, 0, 0,
            [new DepartmanIstatistigiDto(Guid.NewGuid(), "Teknik Destek", enBuyuk, 0, null),
             new DepartmanIstatistigiDto(Guid.NewGuid(), "Faturalandırma", 0, enBuyuk / 2, null)]));
        var vm = new IstatistikGorunumModeli(_api);

        Assert.IsTrue(await vm.YukleAsync());

        Assert.AreEqual(beklenen, vm.EksenAdimi);
    }
}
