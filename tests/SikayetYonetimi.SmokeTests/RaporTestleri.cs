using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using SikayetYonetimi.Contracts.Sikayetler;

namespace SikayetYonetimi.SmokeTests;

// PDF istatistik raporu gercek API + gercek PostgreSQL + gercek QuestPDF ile (Ali karari 17.12).
[TestClass]
public sealed class RaporTestleri
{
    [TestMethod]
    public async Task Admin_donem_raporunu_pdf_olarak_indirir()
    {
        (string eposta, _) = await Yardimci.VatandasAcAsync();
        (HttpClient vatandas, _) = await Ortam.Api.GirisYapAsync(eposta, Yardimci.VatandasSifresi);
        await Kontrol.BasariliAsync(await vatandas.PostAsJsonAsync("/api/v1/sikayetler",
            new SikayetOlusturIstegi("Rapor denemesi şikayeti", "Raporda görünmesi gereken şikayet.", null)));
        (HttpClient admin, _) = await Ortam.Api.GirisYapAsync(ApiFabrikasi.AdminEposta, ApiFabrikasi.AdminSifre);
        string bugun = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(3)).ToString("yyyy-MM-dd");

        HttpResponseMessage cevap = await admin.GetAsync($"/api/v1/istatistikler/rapor?baslangic={bugun}&bitis={bugun}");

        Assert.AreEqual(HttpStatusCode.OK, cevap.StatusCode);
        Assert.AreEqual("application/pdf", cevap.Content.Headers.ContentType?.MediaType);
        StringAssert.StartsWith(cevap.Content.Headers.ContentDisposition?.FileName?.Trim('"'), "sikayet-raporu-");
        byte[] pdf = await cevap.Content.ReadAsByteArrayAsync();
        Assert.AreEqual("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));
    }

    [TestMethod]
    public async Task Gecersiz_aralik_400_ve_Turkce_sebep()
    {
        (HttpClient admin, _) = await Ortam.Api.GirisYapAsync(ApiFabrikasi.AdminEposta, ApiFabrikasi.AdminSifre);

        HttpResponseMessage cevap = await admin.GetAsync("/api/v1/istatistikler/rapor?baslangic=2026-12-10&bitis=2026-12-01");

        JsonElement problem = await Kontrol.ProblemAsync(cevap, HttpStatusCode.BadRequest);
        StringAssert.Contains(problem.GetRawText(), "Bitiş tarihi başlangıç tarihinden önce olamaz.");
    }
}
