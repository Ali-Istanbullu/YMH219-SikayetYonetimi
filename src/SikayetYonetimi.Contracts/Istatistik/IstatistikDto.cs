namespace SikayetYonetimi.Contracts.Istatistik;

// Admin paneli istatistigi. Ortalama cozum suresi saat cinsinden (cozulmus sikayet yoksa null).
public sealed record DepartmanIstatistigiDto(
    Guid? DepartmanId,
    string DepartmanAdi,
    int Acik,
    int Cozulen,
    double? OrtalamaCozumSaati);

public sealed record IstatistikDto(
    int ToplamSikayet,
    int ToplamCozulen,
    int Yonlendirilmemis,
    int OtoCozumBekleyen,
    int OtoCozumleKapanan,
    double OtoCozumOrani,
    IReadOnlyList<DepartmanIstatistigiDto> Departmanlar);
