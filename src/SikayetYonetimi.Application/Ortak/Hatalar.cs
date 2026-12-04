namespace SikayetYonetimi.Application.Ortak;

// Uygulama katmaninin beklenen hatalari. API her birini bir HTTP durum koduna cevirir (ProblemDetails):
//   DogrulamaHatasi -> 400, BulunamadiHatasi -> 404, YetkisizIslemHatasi -> 403, KotaDolduHatasi -> 429.
// (Domain'in is kurali ihlali DomainHatasi -> 409.) Mesajlar Turkce ve kullaniciya aynen gosterilebilir.

public sealed class DogrulamaHatasi(IReadOnlyDictionary<string, string[]> alanHatalari)
    : Exception("Girilen bilgilerde hata var.")
{
    public IReadOnlyDictionary<string, string[]> AlanHatalari { get; } = alanHatalari;
}

public sealed class BulunamadiHatasi(string mesaj) : Exception(mesaj);

public sealed class YetkisizIslemHatasi(string mesaj) : Exception(mesaj);

public sealed class KotaDolduHatasi(DateTimeOffset? yenilenmeZamani)
    : Exception("Bugünkü yapay zekâ hakkınız doldu. Şikayetinizi yapay zekâ olmadan gönderebilirsiniz.")
{
    public DateTimeOffset? YenilenmeZamani { get; } = yenilenmeZamani;
}
