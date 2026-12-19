using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Raporlar;

// PDF istatistik raporunun icerigi. Hesaplar Application'da yapilir; PDF'i ceviren (IPdfRaporUretici) sadece cizer.
// Tarihler Turkiye saatiyle (UTC+3); Bitis dahil.
public sealed record IstatistikRaporuVerisi(
    DateOnly Baslangic,
    DateOnly Bitis,
    DateTimeOffset UretilmeZamani,
    int ToplamSikayet,
    int Cozulen,
    int Acik,
    int Yonlendirilmemis,
    int OtoCozumBekleyen,
    int YuksekOncelikli,
    int OtoCozumleKapanan,
    double OtoCozumOrani,                       // oto-cozumle kapanan / cozulen (0-1)
    double? OrtalamaCozumSaati,                 // cozulenlerin ortalamasi (cozulen yoksa null)
    IReadOnlyList<RaporDepartmanSatiri> Departmanlar,
    IReadOnlyList<RaporSikayetSatiri> Sikayetler,
    bool ListeKesildi);                         // satir siniri asildi: listede sadece en yeni EnFazlaSatir sikayet var

public sealed record RaporDepartmanSatiri(string Departman, int Toplam, int Acik, int Cozulen, double? OrtalamaCozumSaati);

public sealed record RaporSikayetSatiri(DateTimeOffset Olusturma, string Baslik, string Departman, SikayetDurumu Durum,
    Oncelik Oncelik, CozumSekli? CozumSekli, DateTimeOffset? Cozum);
