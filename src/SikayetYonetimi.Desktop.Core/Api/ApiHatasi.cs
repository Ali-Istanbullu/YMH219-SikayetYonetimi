namespace SikayetYonetimi.Desktop.Core.Api;

// API'nin hata cevabi (ProblemDetails) ya da baglanti hatasi. Message kullaniciya aynen gosterilir (Turkce).
// Durum 0: sunucuya hic ulasilamadi.
public sealed class ApiHatasi(int durum, string mesaj, IReadOnlyDictionary<string, string[]> alanHatalari) : Exception(mesaj)
{
    public int Durum { get; } = durum;
    public IReadOnlyDictionary<string, string[]> AlanHatalari { get; } = alanHatalari;

    // Alan hatalari varsa hepsi tek metinde (formda alan alan gosterilmeyen yerler icin).
    public string TumMesajlar => AlanHatalari.Count == 0
        ? Message
        : string.Join(Environment.NewLine, AlanHatalari.Values.SelectMany(m => m));
}
