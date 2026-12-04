namespace SikayetYonetimi.Infrastructure.Kimlik;

// "Web" bolumu: React sitesinin adresi. Maillerdeki baglantilar (e-posta dogrulama, sifre belirleme) buraya gider;
// API'nin CORS izni de bu adrese verilir.
public sealed class WebAyarlari
{
    public const string Bolum = "Web";

    public string AdresTabani { get; set; } = "https://localhost:5173";
}
