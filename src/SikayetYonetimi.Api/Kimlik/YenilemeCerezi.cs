using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.Api.Kimlik;

// Web'de yenileme anahtari HttpOnly cerezde: JavaScript okuyamaz (XSS ile calinamaz). SameSite=Strict: baska siteden
// gelen istekle gonderilmez (CSRF). Path sadece kimlik uclari: diger isteklerde gidip gelmez.
// Masaustu cerez kullanmaz; anahtari govdede alir ve kendisi saklar (DPAPI).
internal static class YenilemeCerezi
{
    public const string Ad = "sy_yenileme";
    private const string Yol = "/api/v1/kimlik";

    public static OturumDto Yaz(HttpResponse cevap, OturumDto oturum)
    {
        cevap.Cookies.Append(Ad, oturum.YenilemeAnahtari!, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = Yol,
            Expires = oturum.YenilemeBitisi
        });
        return oturum with { YenilemeAnahtari = null };   // govdede gitmesin
    }

    public static string? Oku(HttpRequest istek) => istek.Cookies[Ad];

    public static void Sil(HttpResponse cevap) =>
        cevap.Cookies.Delete(Ad, new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = Yol });
}
