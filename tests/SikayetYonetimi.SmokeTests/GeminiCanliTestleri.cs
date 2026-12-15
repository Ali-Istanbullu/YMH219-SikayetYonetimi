using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SikayetYonetimi.Application.YapayZeka;
using SikayetYonetimi.Domain.Sikayetler;
using SikayetYonetimi.Infrastructure.YapayZeka;

namespace SikayetYonetimi.SmokeTests;

// GERCEK Gemini'ye istek (anahtar varsa). Anahtar repoya/CI'a girmez: sadece GEMINI_TEST_ANAHTARI ortam degiskeni
// ayarliysa calisir, yoksa "Inconclusive" (atlandi). Elle calistirma (PowerShell):
//   $env:GEMINI_TEST_ANAHTARI = "<anahtar>"; dotnet test tests/SikayetYonetimi.SmokeTests --filter GeminiCanliTestleri
[TestClass]
public sealed class GeminiCanliTestleri
{
    private static readonly string[] Departmanlar =
        ["Müşteri Hizmetleri", "Faturalandırma", "Teknik Destek", "Kargo ve Teslimat", "İade ve Değişim"];

    private static GeminiYapayZekaServisi Servis()
    {
        string? anahtar = Environment.GetEnvironmentVariable("GEMINI_TEST_ANAHTARI");
        if (string.IsNullOrWhiteSpace(anahtar))
        {
            Assert.Inconclusive("GEMINI_TEST_ANAHTARI yok: gercek Gemini testi atlandi.");
        }
        var ayarlar = new YapayZekaAyarlari { Saglayici = "Gemini", ApiAnahtari = anahtar };
        var istemci = new HttpClient { BaseAddress = ayarlar.AdresTabani, Timeout = TimeSpan.FromSeconds(60) };
        return new GeminiYapayZekaServisi(istemci, Options.Create(ayarlar), NullLogger<GeminiYapayZekaServisi>.Instance);
    }

    [TestMethod]
    public async Task Kizgin_ve_hatali_yazilmis_sikayet()
    {
        YapayZekaAnalizi analiz = await Servis().SikayetiAnalizEtAsync(
            "REZALET!!! 3 haftadir internetim surekli kopuyo kimse ilgilenmiyo beni [TELEFON_1] den arayin yeter artik",
            Departmanlar, CancellationToken.None);

        Console.WriteLine($"duygu={analiz.Duygu} departman={analiz.DepartmanAdi} oto={analiz.OtoCozum}\n{analiz.DuzeltilmisMetin}");
        Assert.AreEqual(Duygu.Kizgin, analiz.Duygu);
        Assert.AreEqual("Teknik Destek", analiz.DepartmanAdi);
        StringAssert.Contains(analiz.DuzeltilmisMetin, "[TELEFON_1]");   // yer tutucu korunmali
    }

    [TestMethod]
    public async Task Kurumsal_dile_ceviri()
    {
        string sonuc = await Servis().KurumsalDileCevirAsync("abi bakıyoz yarın düzelir heralde", CancellationToken.None);

        Console.WriteLine(sonuc);
        Assert.IsGreaterThan(10, sonuc.Length);
    }
}
