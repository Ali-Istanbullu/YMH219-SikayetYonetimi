using System.Text;
using SikayetYonetimi.Application.Raporlar;
using SikayetYonetimi.Domain.Sikayetler;
using SikayetYonetimi.Infrastructure.Raporlar;

namespace SikayetYonetimi.UnitTests.Altyapi;

// Gercek QuestPDF: dosya gercekten PDF mi, uzun liste cok sayfaya bolunuyor mu, bos donem sorunsuz mu.
[TestClass]
public sealed class PdfRaporTestleri
{
    private static readonly DateTimeOffset T = new(2026, 12, 17, 10, 0, 0, TimeSpan.FromHours(3));

    private static IstatistikRaporuVerisi Veri(int sikayetSayisi) => new(
        new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), T,
        ToplamSikayet: sikayetSayisi, Cozulen: sikayetSayisi / 2, Acik: sikayetSayisi - sikayetSayisi / 2, Yonlendirilmemis: 1,
        OtoCozumBekleyen: 1, YuksekOncelikli: 2, OtoCozumleKapanan: 1, OtoCozumOrani: 0.25, OrtalamaCozumSaati: 30.5,
        Departmanlar: [new RaporDepartmanSatiri("Teknik Destek", 3, 1, 2, 12), new RaporDepartmanSatiri("Faturalandırma", 1, 1, 0, null)],
        Sikayetler: [.. Enumerable.Range(0, sikayetSayisi).Select(i => new RaporSikayetSatiri(T.AddHours(-i),
            $"İnternet bağlantısı kopuyor ({i}) — ğüşıöç", i % 2 == 0 ? "Teknik Destek" : "—",
            i % 2 == 0 ? SikayetDurumu.Cozuldu : SikayetDurumu.Yonlendirilmemis, i % 5 == 0 ? Oncelik.Yuksek : Oncelik.Normal,
            i % 2 == 0 ? CozumSekli.NihaiCozum : null, i % 2 == 0 ? T : null))],
        ListeKesildi: false);

    private static int SayfaSayisi(byte[] pdf) =>
        // QuestPDF sayfa agacini sikistirmadan yazar: "/Type /Page" (Pages degil) sayisi = sayfa sayisi.
        System.Text.RegularExpressions.Regex.Matches(Encoding.Latin1.GetString(pdf), @"/Type\s*/Page[^s]").Count;

    [TestMethod]
    public void Rapor_GecerliPdf_TekSayfa()
    {
        byte[] pdf = new QuestPdfRaporUretici().IstatistikRaporu(Veri(5));

        Assert.AreEqual("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));
        Assert.AreEqual(1, SayfaSayisi(pdf));
    }

    [TestMethod]
    public void Rapor_UzunListe_CokSayfa()
    {
        byte[] pdf = new QuestPdfRaporUretici().IstatistikRaporu(Veri(200));

        Assert.IsGreaterThan(3, SayfaSayisi(pdf));
    }

    [TestMethod]
    public void Rapor_BosDonem()
    {
        IstatistikRaporuVerisi bos = Veri(0) with { Departmanlar = [], OrtalamaCozumSaati = null, Cozulen = 0, OtoCozumOrani = 0 };

        byte[] pdf = new QuestPdfRaporUretici().IstatistikRaporu(bos);

        Assert.AreEqual("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));
    }

    [TestMethod]
    [DataRow(null, "—")]
    [DataRow(1.5, "1,5 saat")]
    [DataRow(30.0, "30 saat")]
    [DataRow(60.0, "2,5 gün")]
    public void SureYazimi(double? saat, string beklenen) => Assert.AreEqual(beklenen, QuestPdfRaporUretici.Saat(saat));
}
