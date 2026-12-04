using SikayetYonetimi.Domain.Ortak;

namespace SikayetYonetimi.Domain.Sikayetler;

// Sikayete eklenen dosyanin kaydi (dosyanin kendisi sunucudaki dosya deposunda, DepoAnahtari ile bulunur).
// Kurallar (Ali karari 04.12): sadece resim ve PDF, dosya basina en fazla 5 MB, sikayet basina en fazla 3 dosya.
// Icerigin gercekten resim/PDF oldugu (dosya imzasi) Application katmaninda kontrol edilir; burada tur ve boyut.
public sealed class Ek : Varlik
{
    public const long EnFazlaBoyut = 5 * 1024 * 1024;
    public const int DosyaAdiEnFazla = 255;
    public static readonly IReadOnlySet<string> IzinliIcerikTurleri =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "image/jpeg", "image/png", "image/webp", "application/pdf" };

    private Ek()
    {
        DosyaAdi = "";
        IcerikTuru = "";
        DepoAnahtari = "";
    }

    internal Ek(Guid sikayetId, string dosyaAdi, string icerikTuru, long boyut, string depoAnahtari)
    {
        if (!IzinliIcerikTurleri.Contains(icerikTuru))
        {
            throw new DomainHatasi("Sadece resim (JPEG, PNG, WebP) ve PDF dosyası eklenebilir.");
        }
        if (boyut <= 0 || boyut > EnFazlaBoyut)
        {
            throw new DomainHatasi($"Dosya boyutu en fazla 5 MB olabilir ({SadeceAd(dosyaAdi)}).");
        }
        SikayetId = sikayetId;
        DosyaAdi = Kontrol.Metin(SadeceAd(dosyaAdi), "Dosya adı", DosyaAdiEnFazla);
        IcerikTuru = icerikTuru.ToLowerInvariant();
        Boyut = boyut;
        DepoAnahtari = Kontrol.Metin(depoAnahtari, "Depo anahtarı", 200);
    }

    // Tarayici bazen tam yol gonderir (C:\Users\...\foto.jpg). Sunucu Linux'ta da calisabilir; Path.GetFileName orada
    // '\' karakterini ayirici saymaz. Iki ayirici da elle temizlenir, kullanicinin klasor bilgisi saklanmaz.
    private static string SadeceAd(string? dosyaAdi)
    {
        string ad = dosyaAdi ?? "";
        int son = ad.LastIndexOfAny(['/', '\\']);
        return son >= 0 ? ad[(son + 1)..] : ad;
    }

    public Guid SikayetId { get; private set; }
    public string DosyaAdi { get; private set; }
    public string IcerikTuru { get; private set; }
    public long Boyut { get; private set; }
    public string DepoAnahtari { get; private set; }
}
