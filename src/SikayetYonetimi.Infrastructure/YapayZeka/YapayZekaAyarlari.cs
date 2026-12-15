namespace SikayetYonetimi.Infrastructure.YapayZeka;

// "YapayZeka" bolumu. Saglayici: Yok (kapali) | Gemini (Ali karari 15.12).
// ApiAnahtari SIRDIR: appsettings'e yazilmaz (Render panelinde YapayZeka__ApiAnahtari, gelistirmede user-secrets).
public sealed class YapayZekaAyarlari
{
    public const string Bolum = "YapayZeka";

    public string Saglayici { get; set; } = "Yok";
    public string? ApiAnahtari { get; set; }

    // Olcum (15.12.2026, Ali'nin anahtariyla): gemini-3.5-flash-lite 4,8-5,6 sn'de dogru cevap verdi; 3.8-flash,
    // 3.7-flash, flash-latest o saatte 503 "high demand" dondu ya da 60 sn'yi asti. Asil model 503/500 donerse yedek denenir.
    public string Model { get; set; } = "gemini-3.5-flash-lite";
    public string? YedekModel { get; set; } = "gemini-3.8-flash";
    public Uri AdresTabani { get; set; } = new("https://generativelanguage.googleapis.com/");

    // Vatandas cevabi bekliyor: uzun surerse yapay zekasiz devam edilir (hak dusmez).
    public int ZamanAsimiSaniye { get; set; } = 30;
}
