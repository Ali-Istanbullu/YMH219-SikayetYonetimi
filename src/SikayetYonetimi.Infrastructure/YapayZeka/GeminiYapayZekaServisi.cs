using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SikayetYonetimi.Application.YapayZeka;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Infrastructure.YapayZeka;

// Google Gemini (Ali karari 15.12): POST v1beta/models/{model}:generateContent (gercek cevapla denendi 15.12), "x-goog-api-key" basligi,
// generationConfig.responseMimeType = application/json + responseJsonSchema (cevap semaya uyar).
// Her hata YapayZekaKullanilamiyorHatasi'na cevrilir: vatandas yapay zekasiz devam eder, hakki DUSMEZ.
// Gecersiz cevap (bilinmeyen duygu, listede olmayan departman, bos metin) de kullanilmaz.
// Gonderilen metin zaten maskeli; metin ve API anahtari loglanmaz (sadece model, sure, HTTP durumu).
internal sealed class GeminiYapayZekaServisi(HttpClient istemci, IOptions<YapayZekaAyarlari> ayarlar,
    ILogger<GeminiYapayZekaServisi> log) : IYapayZekaServisi
{
    private readonly YapayZekaAyarlari _ayarlar = ayarlar.Value;

    public async Task<YapayZekaAnalizi> SikayetiAnalizEtAsync(string maskeliMetin, IReadOnlyList<string> departmanlar,
        CancellationToken iptal)
    {
        using JsonDocument cevap = await SorAsync(GeminiIstemleri.AnalizTalimati,
            GeminiIstemleri.AnalizIstemi(maskeliMetin, departmanlar), GeminiIstemleri.AnalizSemasi(departmanlar), iptal);
        JsonElement kok = cevap.RootElement;

        string? duzeltilmis = Metin(kok, "duzeltilmisMetin");
        if (string.IsNullOrWhiteSpace(duzeltilmis) || !Enum.TryParse(Metin(kok, "duygu"), ignoreCase: false, out Duygu duygu)
            || !Enum.IsDefined(duygu))
        {
            throw Gecersiz("duzeltilmisMetin bos ya da duygu gecersiz");
        }
        string? departman = Metin(kok, "departman");
        if (departman is not null && !departmanlar.Contains(departman, StringComparer.CurrentCultureIgnoreCase))
        {
            departman = null;   // "Yok" ya da listede olmayan (uydurulmus) departman: admin atar
        }
        string? otoCozum = Metin(kok, "otoCozum");
        return new YapayZekaAnalizi(duzeltilmis.Trim(), duygu, departman,
            string.IsNullOrWhiteSpace(otoCozum) ? null : otoCozum.Trim());
    }

    public async Task<string> KurumsalDileCevirAsync(string maskeliMetin, CancellationToken iptal)
    {
        using JsonDocument cevap = await SorAsync(GeminiIstemleri.KurumsalTalimat, GeminiIstemleri.KurumsalIstem(maskeliMetin),
            GeminiIstemleri.KurumsalSema, iptal);
        string? metin = Metin(cevap.RootElement, "metin");
        return string.IsNullOrWhiteSpace(metin) ? throw Gecersiz("metin bos") : metin.Trim();
    }

    // Asil model yogunluktan (503) ya da sunucu hatasindan (500) cevap veremezse bir kez yedek modelle denenir.
    private async Task<JsonDocument> SorAsync(string talimat, string istem, object sema, CancellationToken iptal)
    {
        try
        {
            return await SorAsync(_ayarlar.Model, talimat, istem, sema, iptal);
        }
        catch (YapayZekaKullanilamiyorHatasi hata) when (_ayarlar.YedekModel is { Length: > 0 } yedek
            && hata.InnerException is HttpRequestException { StatusCode: HttpStatusCode.ServiceUnavailable or HttpStatusCode.InternalServerError })
        {
            log.LogWarning("Gemini {Model} kullanilamadi ({Durum}), yedek model {Yedek} deneniyor", _ayarlar.Model,
                ((HttpRequestException)hata.InnerException).StatusCode, yedek);
            return await SorAsync(yedek, talimat, istem, sema, iptal);
        }
    }

    // Istegi gonderir, modelin urettigi JSON'u (candidates[0].content.parts[].text) ayristirip dondurur.
    private async Task<JsonDocument> SorAsync(string model, string talimat, string istem, object sema, CancellationToken iptal)
    {
        var govde = new
        {
            systemInstruction = new { parts = new[] { new { text = talimat } } },
            contents = new[] { new { role = "user", parts = new[] { new { text = istem } } } },
            // temperature 0: ayni metne ayni sonuc (duygu tutarli olsun). Yeni modeller yok sayar.
            generationConfig = new { temperature = 0, responseMimeType = "application/json", responseJsonSchema = sema },
        };
        using var istek = new HttpRequestMessage(HttpMethod.Post,
            $"v1beta/models/{Uri.EscapeDataString(model)}:generateContent") { Content = JsonContent.Create(govde) };
        istek.Headers.Add("x-goog-api-key", _ayarlar.ApiAnahtari);

        long baslangic = Stopwatch.GetTimestamp();
        HttpResponseMessage http;
        try
        {
            http = await istemci.SendAsync(istek, iptal);
        }
        catch (HttpRequestException hata)
        {
            throw new YapayZekaKullanilamiyorHatasi("servise bağlanılamadı.", hata);
        }
        catch (TaskCanceledException hata) when (!iptal.IsCancellationRequested)
        {
            throw new YapayZekaKullanilamiyorHatasi("servis zamanında cevap vermedi.", hata);
        }

        using (http)
        {
            string icerik = await http.Content.ReadAsStringAsync(iptal);
            log.LogInformation("Gemini {Model}: HTTP {Durum}, {Sure} ms", model, (int)http.StatusCode,
                (long)Stopwatch.GetElapsedTime(baslangic).TotalMilliseconds);
            if (!http.IsSuccessStatusCode)
            {
                var ic = new HttpRequestException($"Gemini HTTP {(int)http.StatusCode}: {Kisalt(icerik)}", null, http.StatusCode);
                throw new YapayZekaKullanilamiyorHatasi(http.StatusCode switch
                {
                    HttpStatusCode.TooManyRequests => "servisin kullanım sınırı doldu.",
                    HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                        or HttpStatusCode.NotFound => "servis ayarlarında sorun var.",
                    _ => "servis şu an hata veriyor.",
                }, ic);
            }
            return ModelCevabi(icerik);
        }
    }

    private static JsonDocument ModelCevabi(string icerik)
    {
        try
        {
            using JsonDocument zarf = JsonDocument.Parse(icerik);
            JsonElement kok = zarf.RootElement;
            if (kok.TryGetProperty("promptFeedback", out JsonElement geribildirim)
                && geribildirim.TryGetProperty("blockReason", out JsonElement engel))
            {
                throw Gecersiz($"istem engellendi: {engel.GetString()}");
            }
            if (!kok.TryGetProperty("candidates", out JsonElement adaylar) || adaylar.GetArrayLength() == 0)
            {
                throw Gecersiz("aday yok");
            }
            JsonElement aday = adaylar[0];
            string? bitis = aday.TryGetProperty("finishReason", out JsonElement f) ? f.GetString() : null;
            if (bitis is not null and not "STOP")
            {
                throw Gecersiz($"finishReason {bitis}");
            }
            // Dusunme (thought) parcalari atlanir; cevap metni bir ya da birkac parcada gelebilir.
            string metin = string.Concat(aday.GetProperty("content").GetProperty("parts").EnumerateArray()
                .Where(p => !(p.TryGetProperty("thought", out JsonElement d) && d.ValueKind == JsonValueKind.True))
                .Select(p => p.TryGetProperty("text", out JsonElement t) ? t.GetString() : null));
            return JsonDocument.Parse(metin);
        }
        catch (Exception hata) when (hata is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new YapayZekaKullanilamiyorHatasi("servisten anlaşılamayan bir cevap geldi.", hata);
        }
    }

    private static string? Metin(JsonElement nesne, string ad) =>
        nesne.ValueKind == JsonValueKind.Object && nesne.TryGetProperty(ad, out JsonElement e) && e.ValueKind == JsonValueKind.String
            ? e.GetString()
            : null;

    private static YapayZekaKullanilamiyorHatasi Gecersiz(string neden) =>
        new("servisten anlaşılamayan bir cevap geldi.", new InvalidOperationException(neden));

    private static string Kisalt(string metin) => metin.Length <= 500 ? metin : metin[..500];
}
