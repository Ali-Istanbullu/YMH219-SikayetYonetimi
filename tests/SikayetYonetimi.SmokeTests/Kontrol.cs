using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SikayetYonetimi.SmokeTests;

internal static class Kontrol
{
    // Basarisiz cevapta govdeyi (ProblemDetails) de goster: test neden dustu hemen anlasilsin.
    public static async Task BasariliAsync(HttpResponseMessage cevap)
    {
        if (!cevap.IsSuccessStatusCode)
        {
            Assert.Fail($"{(int)cevap.StatusCode} {cevap.RequestMessage?.Method} {cevap.RequestMessage?.RequestUri}: " +
                await cevap.Content.ReadAsStringAsync());
        }
    }

    public static async Task<JsonElement> ProblemAsync(HttpResponseMessage cevap, HttpStatusCode beklenen)
    {
        Assert.AreEqual(beklenen, cevap.StatusCode, await cevap.Content.ReadAsStringAsync());
        Assert.AreEqual("application/problem+json", cevap.Content.Headers.ContentType?.MediaType);
        return await cevap.Content.ReadFromJsonAsync<JsonElement>();
    }

    public static string YeniEposta(string ad) => $"{ad}-{Guid.NewGuid():N}@smoke.test";
}
