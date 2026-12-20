using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SikayetYonetimi.Application.Raporlar;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Infrastructure.Raporlar;

// Istatistik raporunu QuestPDF ile A4 PDF'e cizer: baslik, ozet kutulari, departman tablosu, sikayet listesi,
// her sayfada altta sayfa numarasi. Yazi tipi QuestPDF'in pakette gelen Lato'su (Turkce harfler var); sunucuda
// (Render, Docker) ayrica yazi tipi kurmak gerekmez.
// Lisans: QuestPDF Community (yillik geliri 1M$ altindaki kurum/kisiler icin ucretsiz).
internal sealed class QuestPdfRaporUretici : IPdfRaporUretici
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private const string Mavi = "#1F4E79";
    private const string AcikGri = "#F2F4F7";
    private const string Cizgi = "#D0D5DD";

    static QuestPdfRaporUretici()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = false;   // sadece paketteki yazi tipi: her makinede ayni cikti
    }

    public byte[] IstatistikRaporu(IstatistikRaporuVerisi v) => Document.Create(belge => belge.Page(sayfa =>
    {
        sayfa.Size(PageSizes.A4);
        sayfa.Margin(1.6f, Unit.Centimetre);
        sayfa.DefaultTextStyle(t => t.FontFamily("Lato").FontSize(9.5f).FontColor(Colors.Grey.Darken4));

        sayfa.Header().PaddingBottom(10).Column(baslik =>
        {
            baslik.Item().Text("Şikayet Yönetim Sistemi").FontSize(9).FontColor(Colors.Grey.Darken1);
            baslik.Item().Text("İstatistik Raporu").FontSize(18).Bold().FontColor(Mavi);
            baslik.Item().Text($"Dönem: {v.Baslangic.ToString("d MMMM yyyy", Tr)} – {v.Bitis.ToString("d MMMM yyyy", Tr)}  ·  " +
                               $"Oluşturulma: {v.UretilmeZamani.ToString("d MMMM yyyy HH:mm", Tr)} (TSİ)").FontSize(9);
            baslik.Item().PaddingTop(6).LineHorizontal(1).LineColor(Mavi);
        });

        sayfa.Content().Column(icerik =>
        {
            icerik.Spacing(14);
            icerik.Item().Element(c => OzetKutulari(c, v));
            icerik.Item().Element(c => DepartmanTablosu(c, v));
            icerik.Item().Element(c => SikayetListesi(c, v));
        });

        sayfa.Footer().AlignCenter().Text(t =>
        {
            t.DefaultTextStyle(s => s.FontSize(8).FontColor(Colors.Grey.Darken1));
            t.Span("Sayfa ");
            t.CurrentPageNumber();
            t.Span(" / ");
            t.TotalPages();
        });
    })).GeneratePdf();

    private static void OzetKutulari(IContainer kap, IstatistikRaporuVerisi v)
    {
        (string Etiket, string Deger)[] kutular =
        [
            ("Toplam şikayet", v.ToplamSikayet.ToString(Tr)),
            ("Çözülen", v.Cozulen.ToString(Tr)),
            ("Açık", v.Acik.ToString(Tr)),
            ("Yönlendirilmemiş", v.Yonlendirilmemis.ToString(Tr)),
            ("Vatandaş cevabı bekleyen", v.OtoCozumBekleyen.ToString(Tr)),
            ("Yüksek öncelikli", v.YuksekOncelikli.ToString(Tr)),
            ("Oto-çözüm oranı", v.Cozulen > 0 ? (v.OtoCozumOrani * 100).ToString("0.#", Tr) + " %" : "—"),
            ("Ort. çözüm süresi", Saat(v.OrtalamaCozumSaati)),
        ];
        kap.Column(sutun =>
        {
            sutun.Item().PaddingBottom(4).Text("Özet").FontSize(12).Bold().FontColor(Mavi);
            sutun.Item().Table(tablo =>
            {
                tablo.ColumnsDefinition(c =>
                {
                    for (int i = 0; i < 4; i++) c.RelativeColumn();
                });
                foreach ((string etiket, string deger) in kutular)
                {
                    tablo.Cell().Padding(3).Background(AcikGri).Border(0.5f).BorderColor(Cizgi).Padding(7).Column(k =>
                    {
                        k.Item().Text(deger).FontSize(15).Bold().FontColor(Mavi);
                        k.Item().Text(etiket).FontSize(8.5f).FontColor(Colors.Grey.Darken2);
                    });
                }
            });
            sutun.Item().PaddingTop(3).Text("Oto-çözüm oranı: yapay zekânın önerisiyle kapanan / bütün çözülen şikayetler. " +
                "Sayılar seçilen dönemde oluşturulan şikayetlerin bugünkü durumunu gösterir.").FontSize(8).Italic()
                .FontColor(Colors.Grey.Darken1);
        });
    }

    private static void DepartmanTablosu(IContainer kap, IstatistikRaporuVerisi v) => kap.Column(sutun =>
    {
        sutun.Item().PaddingBottom(4).Text("Departman bazında").FontSize(12).Bold().FontColor(Mavi);
        if (v.Departmanlar.Count == 0)
        {
            sutun.Item().Text("Bu dönemde bir departmana yönlendirilmiş şikayet yok.");
            return;
        }
        sutun.Item().Table(tablo =>
        {
            tablo.ColumnsDefinition(c =>
            {
                c.RelativeColumn(3);
                c.RelativeColumn();
                c.RelativeColumn();
                c.RelativeColumn();
                c.RelativeColumn(1.6f);
            });
            tablo.Header(b =>
            {
                // Sayisal sutunlarin basliklari da degerler gibi saga yasli (yoksa deger yan sutunun altindaymis gibi durur).
                b.Cell().Element(BaslikHucresi).Text("Departman");
                foreach (string ad in new[] { "Toplam", "Açık", "Çözülen", "Ort. çözüm süresi" })
                {
                    b.Cell().Element(BaslikHucresi).AlignRight().Text(ad);
                }
            });
            foreach (RaporDepartmanSatiri d in v.Departmanlar)
            {
                tablo.Cell().Element(Hucre).Text(d.Departman);
                tablo.Cell().Element(Hucre).AlignRight().Text(d.Toplam.ToString(Tr));
                tablo.Cell().Element(Hucre).AlignRight().Text(d.Acik.ToString(Tr));
                tablo.Cell().Element(Hucre).AlignRight().Text(d.Cozulen.ToString(Tr));
                tablo.Cell().Element(Hucre).AlignRight().Text(Saat(d.OrtalamaCozumSaati));
            }
        });
    });

    private static void SikayetListesi(IContainer kap, IstatistikRaporuVerisi v) => kap.Column(sutun =>
    {
        sutun.Item().PaddingBottom(4).Text("Şikayet listesi").FontSize(12).Bold().FontColor(Mavi);
        if (v.Sikayetler.Count == 0)
        {
            sutun.Item().Text("Bu dönemde oluşturulmuş şikayet yok.");
            return;
        }
        if (v.ListeKesildi)
        {
            sutun.Item().PaddingBottom(4).Text($"Listede en yeni {v.Sikayetler.Count.ToString(Tr)} şikayet var " +
                $"(dönemde toplam {v.ToplamSikayet.ToString(Tr)}); yukarıdaki sayılar hepsinden hesaplandı.").FontSize(8).Italic();
        }
        sutun.Item().Table(tablo =>
        {
            tablo.ColumnsDefinition(c =>
            {
                c.ConstantColumn(62);
                c.RelativeColumn(3.2f);
                c.RelativeColumn(1.6f);
                c.RelativeColumn(1.5f);
                c.ConstantColumn(44);
                c.ConstantColumn(62);
            });
            tablo.Header(b =>
            {
                foreach (string ad in new[] { "Tarih", "Başlık", "Departman", "Durum", "Öncelik", "Çözüm" })
                {
                    b.Cell().Element(BaslikHucresi).Text(ad);
                }
            });
            foreach (RaporSikayetSatiri s in v.Sikayetler)
            {
                tablo.Cell().Element(Hucre).Text(s.Olusturma.ToString("dd.MM.yyyy", Tr));
                tablo.Cell().Element(Hucre).Text(s.Baslik);
                tablo.Cell().Element(Hucre).Text(s.Departman);
                tablo.Cell().Element(Hucre).Text(DurumAdi(s));
                tablo.Cell().Element(Hucre).Text(t =>
                {
                    TextSpanDescriptor oncelik = t.Span(s.Oncelik == Oncelik.Yuksek ? "Yüksek" : "Normal");
                    if (s.Oncelik == Oncelik.Yuksek) oncelik.Bold().FontColor(Colors.Red.Darken2);
                });
                tablo.Cell().Element(Hucre).Text(s.Cozum?.ToString("dd.MM.yyyy", Tr) ?? "—");
            }
        });
    });

    private static IContainer BaslikHucresi(IContainer c) =>
        c.Background(Mavi).PaddingVertical(4).PaddingHorizontal(5).DefaultTextStyle(t => t.FontColor(Colors.White).Bold().FontSize(8.5f));

    private static IContainer Hucre(IContainer c) =>
        c.BorderBottom(0.5f).BorderColor(Cizgi).PaddingVertical(3).PaddingHorizontal(5).DefaultTextStyle(t => t.FontSize(8.5f));

    // Arayuzdeki adlarla ayni.
    internal static string DurumAdi(RaporSikayetSatiri s) => s.Durum switch
    {
        SikayetDurumu.OtoCozumBekliyor => "Vatandaşın cevabı bekleniyor",
        SikayetDurumu.Yonlendirilmemis => "Yönlendirilmemiş",
        SikayetDurumu.Departmanda => "Departmanda",
        SikayetDurumu.Cozuldu => s.CozumSekli == CozumSekli.OtoCozum ? "Çözüldü (otomatik)" : "Çözüldü",
        _ => s.Durum.ToString(),
    };

    // 1,5 saat / 2,3 gün
    internal static string Saat(double? saat) => saat switch
    {
        null => "—",
        < 48 => $"{saat.Value.ToString("0.#", Tr)} saat",
        _ => $"{(saat.Value / 24).ToString("0.#", Tr)} gün",
    };
}
