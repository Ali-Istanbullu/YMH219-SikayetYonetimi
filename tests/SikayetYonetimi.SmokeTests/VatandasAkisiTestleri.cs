using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SikayetYonetimi.Contracts.Kimlik;
using SikayetYonetimi.Contracts.Ortak;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Contracts.YapayZeka;

namespace SikayetYonetimi.SmokeTests;

[TestClass]
public sealed class VatandasAkisiTestleri
{
    private const string Sifre = "Guclu.Sifre1";

    // Web'in yapacagi gibi: kayit -> dogrulama maili -> dogrulama -> cerezli giris -> cerezle yenileme -> sikayet (yapay
    // zeka kapali: analiz 503, sikayet yine alinir) -> ek -> liste -> detay -> ek indirme -> cikis.
    [TestMethod]
    public async Task Kayittan_sikayete_web_akisi()
    {
        string eposta = Kontrol.YeniEposta("vatandas");
        HttpClient web = Ortam.Api.Istemci();

        await Kontrol.BasariliAsync(await web.PostAsJsonAsync("/api/v1/kimlik/kayit", new KayitIstegi("Ayşe Yılmaz", eposta, Sifre)));
        // Dogrulanmadan giris yok.
        await Kontrol.ProblemAsync(await web.PostAsJsonAsync("/api/v1/kimlik/giris", new GirisIstegi(eposta, Sifre)), HttpStatusCode.Unauthorized);

        (Guid kullaniciId, string kod) = Posta.BaglantiCoz(await Ortam.Posta.BekleAsync(eposta, "doğrulayın"));
        await Kontrol.BasariliAsync(await web.PostAsJsonAsync("/api/v1/kimlik/eposta-dogrulama", new EpostaDogrulaIstegi(kullaniciId, kod)));

        // Cerezli giris: yenileme anahtari govdede YOK, HttpOnly cerezde.
        HttpResponseMessage giris = await web.PostAsJsonAsync("/api/v1/kimlik/giris?cerez=true", new GirisIstegi(eposta, Sifre));
        await Kontrol.BasariliAsync(giris);
        OturumDto oturum = (await giris.Content.ReadFromJsonAsync<OturumDto>())!;
        Assert.IsNull(oturum.YenilemeAnahtari);
        string cerez = giris.Headers.GetValues("Set-Cookie").Single();
        StringAssert.Contains(cerez.ToLowerInvariant(), "httponly");
        StringAssert.Contains(cerez.ToLowerInvariant(), "samesite=strict");
        Assert.AreEqual("Vatandas", oturum.Kullanici.Rol);

        // Yenileme govdesiz: cerez kullanilir, yeni erisim anahtari gelir.
        HttpResponseMessage yenileme = await web.PostAsJsonAsync("/api/v1/kimlik/oturum-yenileme", new OturumYenileIstegi(null));
        await Kontrol.BasariliAsync(yenileme);
        oturum = (await yenileme.Content.ReadFromJsonAsync<OturumDto>())!;
        web.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", oturum.ErisimAnahtari);

        await Kontrol.ProblemAsync(await web.PostAsJsonAsync("/api/v1/sikayet-analizleri", new SikayetAnalizIstegi("Faturam iki kez kesildi.")),
            HttpStatusCode.ServiceUnavailable);
        KotaDurumuDto kota = (await web.GetFromJsonAsync<KotaDurumuDto>("/api/v1/sikayet-analizleri/kota"))!;
        Assert.AreEqual(3, kota.KalanHak, "Yapay zeka calismadiysa hak dusmemeli.");

        HttpResponseMessage olustur = await web.PostAsJsonAsync("/api/v1/sikayetler",
            new SikayetOlusturIstegi("Fatura iki kez kesildi", "Bu ay faturam iki kez kesildi, düzeltilmesini istiyorum.", null));
        Assert.AreEqual(HttpStatusCode.Created, olustur.StatusCode);
        Guid sikayetId = (await olustur.Content.ReadFromJsonAsync<OlusturulanKayitDto>())!.Id;
        Assert.AreEqual($"/api/v1/sikayetler/{sikayetId}", olustur.Headers.Location!.AbsolutePath);

        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4];
        using var form = new MultipartFormDataContent { { new ByteArrayContent(png), "dosya", "fatura.png" } };
        HttpResponseMessage ekCevap = await web.PostAsync($"/api/v1/sikayetler/{sikayetId}/ekler", form);
        Assert.AreEqual(HttpStatusCode.Created, ekCevap.StatusCode, await ekCevap.Content.ReadAsStringAsync());
        EkDto ek = (await ekCevap.Content.ReadFromJsonAsync<EkDto>())!;
        Assert.AreEqual("image/png", ek.IcerikTuru);

        SayfaDto<SikayetOzetiDto> liste = (await web.GetFromJsonAsync<SayfaDto<SikayetOzetiDto>>("/api/v1/sikayetler"))!;
        Assert.AreEqual(1, liste.Toplam);
        Assert.AreEqual("Yonlendirilmemis", liste.Ogeler[0].Durum);

        SikayetDetayDto detay = (await web.GetFromJsonAsync<SikayetDetayDto>($"/api/v1/sikayetler/{sikayetId}"))!;
        Assert.HasCount(1, detay.Ekler);
        Assert.IsFalse(detay.YapayZekaKullanildi);

        HttpResponseMessage indir = await web.GetAsync($"/api/v1/sikayetler/{sikayetId}/ekler/{ek.Id}");
        CollectionAssert.AreEqual(png, await indir.Content.ReadAsByteArrayAsync());
        Assert.AreEqual("attachment", indir.Content.Headers.ContentDisposition?.DispositionType);
        Assert.AreEqual("nosniff", indir.Headers.GetValues("X-Content-Type-Options").Single());

        // Cikis: cerez silinir, ayni anahtarla yenileme artik olmaz.
        await Kontrol.BasariliAsync(await web.PostAsJsonAsync("/api/v1/kimlik/cikis", new OturumYenileIstegi(null)));
        await Kontrol.ProblemAsync(await web.PostAsJsonAsync("/api/v1/kimlik/oturum-yenileme", new OturumYenileIstegi(null)),
            HttpStatusCode.Unauthorized);
    }

    // Masaustu gibi govdeyle yenileme; kullanilmis anahtar tekrar gelirse butun oturumlar kapanir.
    [TestMethod]
    public async Task Kullanilmis_yenileme_anahtari_tekrar_gelirse_butun_oturumlar_kapanir()
    {
        (string eposta, _) = await Yardimci.VatandasAcAsync();
        (HttpClient istemci, OturumDto ilk) = await Ortam.Api.GirisYapAsync(eposta, Yardimci.VatandasSifresi);

        HttpResponseMessage yenileme = await istemci.PostAsJsonAsync("/api/v1/kimlik/oturum-yenileme", new OturumYenileIstegi(ilk.YenilemeAnahtari));
        OturumDto ikinci = (await yenileme.Content.ReadFromJsonAsync<OturumDto>())!;
        Assert.AreNotEqual(ilk.YenilemeAnahtari, ikinci.YenilemeAnahtari);

        await Kontrol.ProblemAsync(await istemci.PostAsJsonAsync("/api/v1/kimlik/oturum-yenileme", new OturumYenileIstegi(ilk.YenilemeAnahtari)),
            HttpStatusCode.Unauthorized);
        await Kontrol.ProblemAsync(await istemci.PostAsJsonAsync("/api/v1/kimlik/oturum-yenileme", new OturumYenileIstegi(ikinci.YenilemeAnahtari)),
            HttpStatusCode.Unauthorized);
    }

    [TestMethod]
    public async Task Gecersiz_sifre_alan_alan_Turkce_hata_doner()
    {
        HttpResponseMessage cevap = await Ortam.Api.Istemci().PostAsJsonAsync("/api/v1/kimlik/kayit",
            new KayitIstegi("Ali Veli", Kontrol.YeniEposta("zayif"), "zayif"));
        var problem = await Kontrol.ProblemAsync(cevap, HttpStatusCode.BadRequest);
        Assert.IsGreaterThanOrEqualTo(3, problem.GetProperty("errors").GetProperty("Sifre").GetArrayLength());
    }
}
