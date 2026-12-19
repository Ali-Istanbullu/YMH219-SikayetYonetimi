using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SikayetYonetimi.Application.Istatistikler;
using SikayetYonetimi.Application.Raporlar;
using SikayetYonetimi.Contracts.Istatistik;
using SikayetYonetimi.Infrastructure.Kimlik;

namespace SikayetYonetimi.Api.Controllers;

/// <summary>Admin istatistigi: departman basina acik/cozulen, ortalama cozum suresi, oto-cozum orani; tarih aralikli PDF rapor.</summary>
[ApiController]
[Route("api/v1/istatistikler")]
[Authorize(Roles = Roller.Admin)]
[Produces("application/json")]
public sealed class IstatistiklerController(ISender mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IstatistikDto>(StatusCodes.Status200OK)]
    public Task<IstatistikDto> Getir(CancellationToken iptal) => mediator.Send(new IstatistikSorgusu(), iptal);

    /// <summary>Secilen tarih araliginda (Turkiye saati, iki gun de dahil) olusturulan sikayetlerin PDF raporu.</summary>
    /// <param name="baslangic">Ornek: 2026-12-01</param>
    /// <param name="bitis">Ornek: 2026-12-31</param>
    /// <param name="iptal">Istek iptali</param>
    [HttpGet("rapor")]
    [Produces(RaporDosyasi.IcerikTuru)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, RaporDosyasi.IcerikTuru)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<FileContentResult> Rapor([FromQuery] DateOnly baslangic, [FromQuery] DateOnly bitis, CancellationToken iptal)
    {
        RaporDosyasi rapor = await mediator.Send(new IstatistikRaporuSorgusu(baslangic, bitis), iptal);
        return File(rapor.Icerik, RaporDosyasi.IcerikTuru, rapor.DosyaAdi);
    }
}
