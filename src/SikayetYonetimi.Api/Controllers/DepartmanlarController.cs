using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SikayetYonetimi.Application.Departmanlar;
using SikayetYonetimi.Contracts.Departmanlar;
using SikayetYonetimi.Infrastructure.Kimlik;

namespace SikayetYonetimi.Api.Controllers;

/// <summary>Departmanlar. Calisan listeyi gorur (aktarma icin); ekleme/duzenleme admin.</summary>
[ApiController]
[Route("api/v1/departmanlar")]
[Authorize(Roles = Roller.Calisan + "," + Roller.Admin)]
[Produces("application/json")]
public sealed class DepartmanlarController(ISender mediator) : ControllerBase
{
    /// <summary>Departman listesi. sadeceAktif=false pasifleri de getirir (admin paneli).</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<DepartmanDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<DepartmanDto>> Listele([FromQuery] bool sadeceAktif = true, CancellationToken iptal = default) =>
        mediator.Send(new DepartmanlarSorgusu(sadeceAktif), iptal);

    /// <summary>Yeni departman.</summary>
    [HttpPost]
    [Authorize(Roles = Roller.Admin)]
    [ProducesResponseType<DepartmanDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Ekle(DepartmanIstegi istek, CancellationToken iptal)
    {
        DepartmanDto departman = await mediator.Send(new DepartmanKaydetKomutu(null, istek.Ad, istek.Aktif), iptal);
        return Created($"/api/v1/departmanlar/{departman.Id}", departman);
    }

    /// <summary>Departmani yeniden adlandir / pasiflestir / aktiflestir (silme yok: gecmis bozulmasin).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roller.Admin)]
    [ProducesResponseType<DepartmanDto>(StatusCodes.Status200OK)]
    public Task<DepartmanDto> Guncelle(Guid id, DepartmanIstegi istek, CancellationToken iptal) =>
        mediator.Send(new DepartmanKaydetKomutu(id, istek.Ad, istek.Aktif), iptal);
}
