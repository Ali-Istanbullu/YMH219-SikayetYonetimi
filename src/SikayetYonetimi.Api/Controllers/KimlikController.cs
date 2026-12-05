using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SikayetYonetimi.Api.Kimlik;
using SikayetYonetimi.Application.Kimlik;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.Api.Controllers;

/// <summary>Hesap ve oturum: kayit, e-posta dogrulama, giris, oturum yenileme, cikis, sifre.</summary>
/// <remarks>Giris yapmamis kullanicinin uclari istek sinirina tabi (kaba kuvvet ve mail bombardimanina karsi).
/// Girissiz uclar tek tek [AllowAnonymous]; sinif duzeyinde DEGIL (sinifta olsa "ben" ucunun [Authorize]'unu da ezerdi).</remarks>
[ApiController]
[Route("api/v1/kimlik")]
[Produces("application/json")]
public sealed class KimlikController(ISender mediator) : ControllerBase
{
    /// <summary>Vatandas kaydi. Hesap olsun olmasin ayni cevap; dogrulama baglantisi maile gider.</summary>
    [AllowAnonymous]   // girissiz (giris, kayit, sifre); varsayilan "giris gerekir"
    [HttpPost("kayit")]
    [EnableRateLimiting(Program.KimlikSiniri)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> KayitOl(KayitIstegi istek, CancellationToken iptal)
    {
        await mediator.Send(new KayitOlKomutu(istek.AdSoyad, istek.Eposta, istek.Sifre), iptal);
        return NoContent();
    }

    /// <summary>Maildeki baglantidaki kodla e-posta dogrulama.</summary>
    [AllowAnonymous]   // girissiz (giris, kayit, sifre); varsayilan "giris gerekir"
    [HttpPost("eposta-dogrulama")]
    [EnableRateLimiting(Program.KimlikSiniri)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> EpostaDogrula(EpostaDogrulaIstegi istek, CancellationToken iptal)
    {
        await mediator.Send(new EpostaDogrulaKomutu(istek.KullaniciId, istek.Kod), iptal);
        return NoContent();
    }

    /// <summary>Dogrulama mailini yeniden gonder (hesap yoksa ya da dogrulanmissa sessizce bir sey yapmaz).</summary>
    [AllowAnonymous]   // girissiz (giris, kayit, sifre); varsayilan "giris gerekir"
    [HttpPost("dogrulama-maili")]
    [EnableRateLimiting(Program.KimlikSiniri)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DogrulamaMailiniTekrarGonder(EpostaIstegi istek, CancellationToken iptal)
    {
        await mediator.Send(new DogrulamaMailiniTekrarGonderKomutu(istek.Eposta), iptal);
        return NoContent();
    }

    /// <summary>Giris. cerez=true (web): yenileme anahtari HttpOnly cereze yazilir, govdede donmez.</summary>
    [AllowAnonymous]   // girissiz (giris, kayit, sifre); varsayilan "giris gerekir"
    [HttpPost("giris")]
    [EnableRateLimiting(Program.KimlikSiniri)]
    [ProducesResponseType<OturumDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<OturumDto> GirisYap(GirisIstegi istek, [FromQuery] bool cerez, CancellationToken iptal)
    {
        OturumDto oturum = await mediator.Send(new GirisYapKomutu(istek.Eposta, istek.Sifre), iptal);
        return cerez ? YenilemeCerezi.Yaz(Response, oturum) : oturum;
    }

    /// <summary>Oturum yenileme. Anahtar govdede (masaustu) ya da cerezde (web); her yenilemede anahtar degisir.</summary>
    [AllowAnonymous]   // girissiz (giris, kayit, sifre); varsayilan "giris gerekir"
    [HttpPost("oturum-yenileme")]
    [ProducesResponseType<OturumDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<OturumDto> OturumYenile(OturumYenileIstegi istek, CancellationToken iptal)
    {
        bool cerezden = string.IsNullOrEmpty(istek.YenilemeAnahtari);
        string anahtar = (cerezden ? YenilemeCerezi.Oku(Request) : istek.YenilemeAnahtari)
            ?? throw new KimlikDogrulamaHatasi("Oturumunuzun süresi doldu; tekrar giriş yapın.");
        OturumDto oturum = await mediator.Send(new OturumYenileKomutu(anahtar), iptal);
        return cerezden ? YenilemeCerezi.Yaz(Response, oturum) : oturum;
    }

    /// <summary>Cikis: yenileme anahtari iptal edilir (erisim anahtari en fazla 15 dk daha gecerli kalir).</summary>
    [AllowAnonymous]   // girissiz (giris, kayit, sifre); varsayilan "giris gerekir"
    [HttpPost("cikis")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CikisYap(OturumYenileIstegi istek, CancellationToken iptal)
    {
        string? anahtar = string.IsNullOrEmpty(istek.YenilemeAnahtari) ? YenilemeCerezi.Oku(Request) : istek.YenilemeAnahtari;
        if (anahtar is not null)
        {
            await mediator.Send(new CikisYapKomutu(anahtar), iptal);
        }
        YenilemeCerezi.Sil(Response);
        return NoContent();
    }

    /// <summary>Sifre sifirlama baglantisi iste (hesap olsun olmasin ayni cevap).</summary>
    [AllowAnonymous]   // girissiz (giris, kayit, sifre); varsayilan "giris gerekir"
    [HttpPost("sifre-sifirlama")]
    [EnableRateLimiting(Program.KimlikSiniri)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SifreSifirlamaIste(EpostaIstegi istek, CancellationToken iptal)
    {
        await mediator.Send(new SifreSifirlamaIsteKomutu(istek.Eposta), iptal);
        return NoContent();
    }

    /// <summary>Maildeki baglantiyla yeni sifre (sifre sifirlama ve calisanin ilk sifresi).</summary>
    [AllowAnonymous]   // girissiz (giris, kayit, sifre); varsayilan "giris gerekir"
    [HttpPost("sifre")]
    [EnableRateLimiting(Program.KimlikSiniri)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SifreBelirle(SifreBelirleIstegi istek, CancellationToken iptal)
    {
        await mediator.Send(new SifreBelirleKomutu(istek.KullaniciId, istek.Kod, istek.YeniSifre), iptal);
        return NoContent();
    }

    /// <summary>Giris yapmis kullanicinin bilgileri.</summary>
    [Authorize]
    [HttpGet("ben")]
    [ProducesResponseType<KullaniciDto>(StatusCodes.Status200OK)]
    public Task<KullaniciDto> Ben(CancellationToken iptal) => mediator.Send(new BenSorgusu(), iptal);
}
