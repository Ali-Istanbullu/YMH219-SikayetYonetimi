using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Application.YapayZeka;
using SikayetYonetimi.Domain.Ortak;

namespace SikayetYonetimi.Api.Hatalar;

// Hatalari HTTP cevabina (RFC 9457 ProblemDetails) cevirir. Beklenen hatalarin mesaji Turkce ve kullaniciya aynen
// gosterilir; loga hata olarak yazilmaz (kullanici hatasi, sistem hatasi degil).
// Beklenmeyen hata (bug, veritabani kopuk ...): loga butun ayrintisiyla, kullaniciya tek genel mesaj + izleme kimligi
// (destek icin logda bulunabilsin). Ayrinti (yigin izi, SQL) disari sizmaz.
internal sealed class HataYakalayici(IProblemDetailsService problemler, ILogger<HataYakalayici> log) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception hata, CancellationToken iptal)
    {
        if (hata is OperationCanceledException && http.RequestAborted.IsCancellationRequested)
        {
            return true;   // istemci baglantiyi kesti; cevap gidecek kimse yok
        }

        (int kod, string baslik) = hata switch
        {
            DogrulamaHatasi => (StatusCodes.Status400BadRequest, "Geçersiz istek"),
            KimlikDogrulamaHatasi => (StatusCodes.Status401Unauthorized, "Giriş yapılamadı"),
            YetkisizIslemHatasi => (StatusCodes.Status403Forbidden, "Yetkisiz işlem"),
            BulunamadiHatasi => (StatusCodes.Status404NotFound, "Bulunamadı"),
            DomainHatasi => (StatusCodes.Status409Conflict, "İşlem yapılamadı"),
            KotaDolduHatasi => (StatusCodes.Status429TooManyRequests, "Hak doldu"),
            YapayZekaKullanilamiyorHatasi => (StatusCodes.Status503ServiceUnavailable, "Yapay zekâ kullanılamıyor"),
            _ => (StatusCodes.Status500InternalServerError, "Sunucu hatası")
        };

        ProblemDetails problem = hata is DogrulamaHatasi dogrulama
            ? new ValidationProblemDetails(dogrulama.AlanHatalari.ToDictionary(a => a.Key, a => a.Value))
            : new ProblemDetails();
        problem.Status = kod;
        problem.Title = baslik;
        problem.Detail = kod == StatusCodes.Status500InternalServerError
            ? "Beklenmeyen bir hata oluştu. Sorun sürerse yöneticiye bu kodla başvurun: " + http.TraceIdentifier
            : hata.Message;

        if (hata is KotaDolduHatasi { YenilenmeZamani: { } yenilenme })
        {
            problem.Extensions["yenilenmeZamani"] = yenilenme;
            http.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling((yenilenme - DateTimeOffset.UtcNow).TotalSeconds)).ToString();
        }

        if (kod == StatusCodes.Status500InternalServerError)
        {
            log.LogError(hata, "Beklenmeyen hata: {Yontem} {Yol}", http.Request.Method, http.Request.Path);
        }
        else if (kod == StatusCodes.Status503ServiceUnavailable)
        {
            log.LogWarning(hata, "Yapay zeka kullanilamadi.");
        }

        http.Response.StatusCode = kod;
        return await problemler.TryWriteAsync(new ProblemDetailsContext { HttpContext = http, ProblemDetails = problem, Exception = hata });
    }
}
