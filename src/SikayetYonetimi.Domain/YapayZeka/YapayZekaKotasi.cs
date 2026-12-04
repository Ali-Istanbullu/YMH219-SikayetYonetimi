namespace SikayetYonetimi.Domain.YapayZeka;

// Vatandas basina yapay zeka hakki (Ali karari 04.12): son 24 saatte (kayan pencere) en fazla 3 sikayet analizi.
// Hak bittiginde sikayet yine alinir, sadece yapay zekasiz (Yonlendirilmemis kuyruguna duser).
public static class YapayZekaKotasi
{
    public const int Hak = 3;
    public static readonly TimeSpan Pencere = TimeSpan.FromHours(24);

    // simdi'den geriye 24 saat icindeki kullanimlara gore kalan hak (0..3).
    public static int KalanHak(IEnumerable<DateTimeOffset> kullanimZamanlari, DateTimeOffset simdi)
    {
        DateTimeOffset baslangic = simdi - Pencere;
        int kullanilan = kullanimZamanlari.Count(z => z > baslangic && z <= simdi);
        return Math.Max(0, Hak - kullanilan);
    }

    // Hak bittiyse en eski kullanimin pencereden cikacagi an (kullaniciya "su saatte yenilenir" demek icin).
    public static DateTimeOffset? YenilenmeZamani(IEnumerable<DateTimeOffset> kullanimZamanlari, DateTimeOffset simdi)
    {
        DateTimeOffset baslangic = simdi - Pencere;
        List<DateTimeOffset> pencerede = [.. kullanimZamanlari.Where(z => z > baslangic && z <= simdi).Order()];
        return pencerede.Count < Hak ? null : pencerede[pencerede.Count - Hak] + Pencere;
    }
}
