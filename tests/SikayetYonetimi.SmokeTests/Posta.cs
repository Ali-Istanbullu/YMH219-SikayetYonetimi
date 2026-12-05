using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SikayetYonetimi.SmokeTests;

// Mailpit'in HTTP API'si: API'nin gercekten SMTP ile gonderdigi mailleri okur.
public sealed partial class Posta(Uri adres)
{
    private readonly HttpClient _http = new() { BaseAddress = adres };

    // Aliciya gelen, konusu verilen metni iceren son mailin duz metni. Mail gonderimi istekle ayni anda biter; yine de
    // kisa sure beklenir (en cok 10 sn).
    public async Task<string> BekleAsync(string alici, string konuParcasi)
    {
        for (int deneme = 0; deneme < 50; deneme++)
        {
            JsonElement liste = await _http.GetFromJsonAsync<JsonElement>($"/api/v1/search?query=to:{Uri.EscapeDataString(alici)}");
            foreach (JsonElement mesaj in liste.GetProperty("messages").EnumerateArray())
            {
                if (mesaj.GetProperty("Subject").GetString()!.Contains(konuParcasi, StringComparison.Ordinal))
                {
                    JsonElement tam = await _http.GetFromJsonAsync<JsonElement>($"/api/v1/message/{mesaj.GetProperty("ID").GetString()}");
                    return tam.GetProperty("Text").GetString()!;
                }
            }
            await Task.Delay(200);
        }
        throw new AssertFailedException($"{alici} adresine '{konuParcasi}' konulu mail gelmedi.");
    }

    // Maildeki baglantidan kullanici kimligi ve kod (web sayfasinin yapacagi gibi).
    public static (Guid KullaniciId, string Kod) BaglantiCoz(string metin)
    {
        Match m = BaglantiDeseni().Match(metin);
        Assert.IsTrue(m.Success, "Mailde baglanti yok: " + metin);
        return (Guid.Parse(m.Groups[1].Value), Uri.UnescapeDataString(m.Groups[2].Value));
    }

    [GeneratedRegex(@"https://web\.smoke\.test/\S+\?kullanici=([0-9a-f-]{36})&kod=(\S+)")]
    private static partial Regex BaglantiDeseni();
}
