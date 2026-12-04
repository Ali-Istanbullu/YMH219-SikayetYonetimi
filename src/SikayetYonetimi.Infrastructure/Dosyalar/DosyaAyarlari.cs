namespace SikayetYonetimi.Infrastructure.Dosyalar;

// "Dosyalar" bolumu. Goreli yollar uygulama klasorune gore cozulur.
public sealed class DosyaAyarlari
{
    public const string Bolum = "Dosyalar";

    // Sikayet ekleri.
    public string Klasor { get; set; } = "sunucu-verisi/ekler";

    // ASP.NET Data Protection anahtarlari (mail baglantilarindaki kodlari imzalar). Diskte kalici olmali: yoksa
    // sunucu her yeniden basladiginda gonderilmis dogrulama / sifre baglantilari gecersiz olur.
    public string AnahtarKlasoru { get; set; } = "sunucu-verisi/anahtarlar";
}
