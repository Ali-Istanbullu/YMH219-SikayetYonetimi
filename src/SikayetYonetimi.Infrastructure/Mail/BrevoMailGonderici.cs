using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SikayetYonetimi.Application.Bildirimler;

namespace SikayetYonetimi.Infrastructure.Mail;

// Brevo islemsel mail API'si, HTTPS (443) uzerinden: POST /v3/smtp/email, "api-key" basligi, basari 201.
// Brevo tek istekte sadece BIR govde turu kabul ediyor (htmlContent YA DA textContent): HTML gonderilir.
// Tekrar denenmez: ilk istek aslinda ulastiysa ikinci deneme ayni maili iki kez gonderir.
// API anahtari ve alici adresi loglanmaz.
internal sealed class BrevoMailGonderici(HttpClient istemci, IOptions<BrevoAyarlari> ayarlar,
    ILogger<BrevoMailGonderici> log) : IMailGonderici
{
    private readonly BrevoAyarlari _ayarlar = ayarlar.Value;

    public async Task GonderAsync(MailMesaji mesaj, CancellationToken iptal)
    {
        var govde = new
        {
            sender = new { name = _ayarlar.GonderenAd, email = _ayarlar.GonderenAdres },
            to = new[] { new { email = mesaj.Alici } },
            subject = mesaj.Konu,
            htmlContent = mesaj.Html,
        };
        using var istek = new HttpRequestMessage(HttpMethod.Post, "v3/smtp/email") { Content = JsonContent.Create(govde) };
        istek.Headers.Add("api-key", _ayarlar.ApiAnahtari);
        istek.Headers.Accept.ParseAdd("application/json");

        HttpResponseMessage cevap;
        try
        {
            cevap = await istemci.SendAsync(istek, iptal);
        }
        catch (HttpRequestException hata)
        {
            throw new MailGonderilemediHatasi("Mail gönderilemedi (Brevo'ya bağlanılamadı).", hata);
        }
        catch (TaskCanceledException hata) when (!iptal.IsCancellationRequested)
        {
            throw new MailGonderilemediHatasi("Mail gönderilemedi (Brevo zamanında cevap vermedi).", hata);
        }

        using (cevap)
        {
            if (cevap.IsSuccessStatusCode)
            {
                log.LogInformation("Mail gonderildi (Brevo): {Konu}", mesaj.Konu);
                return;
            }
            // Brevo'nun hata cevabi { "code": "...", "message": "..." }: loga (anahtar/alici icermez).
            string ayrinti = await cevap.Content.ReadAsStringAsync(iptal);
            throw new MailGonderilemediHatasi(cevap.StatusCode switch
            {
                HttpStatusCode.Unauthorized => "Mail gönderilemedi (Brevo API anahtarı geçersiz).",
                HttpStatusCode.TooManyRequests => "Mail gönderilemedi (Brevo günlük gönderim sınırı doldu).",
                _ => $"Mail gönderilemedi (Brevo HTTP {(int)cevap.StatusCode}).",
            }, new HttpRequestException($"Brevo HTTP {(int)cevap.StatusCode}: {Kisalt(ayrinti)}", null, cevap.StatusCode));
        }
    }

    private static string Kisalt(string metin) => metin.Length <= 500 ? metin : metin[..500];
}
