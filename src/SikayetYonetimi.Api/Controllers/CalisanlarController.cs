using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SikayetYonetimi.Application.Kimlik;
using SikayetYonetimi.Contracts.Kimlik;
using SikayetYonetimi.Infrastructure.Kimlik;

namespace SikayetYonetimi.Api.Controllers;

/// <summary>Calisan hesaplari (admin). Acilan calisana sifre belirleme baglantisi maile gider.</summary>
[ApiController]
[Route("api/v1/calisanlar")]
[Authorize(Roles = Roller.Admin)]
[Produces("application/json")]
public sealed class CalisanlarController(ISender mediator) : ControllerBase
{
    /// <summary>Calisan listesi (sifresini belirlemis mi dahil).</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CalisanDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<CalisanDto>> Listele(CancellationToken iptal) => mediator.Send(new CalisanlarSorgusu(), iptal);

    /// <summary>Calisan hesabi ac.</summary>
    [HttpPost]
    [ProducesResponseType<CalisanDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Olustur(CalisanOlusturIstegi istek, CancellationToken iptal)
    {
        CalisanDto calisan = await mediator.Send(new CalisanOlusturKomutu(istek.AdSoyad, istek.Eposta, istek.DepartmanId), iptal);
        return Created($"/api/v1/calisanlar/{calisan.Id}", calisan);
    }

    /// <summary>Departman degistir / pasiflestir. Pasif ya da departmani degisen calisanin oturumlari kapanir.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<CalisanDto>(StatusCodes.Status200OK)]
    public Task<CalisanDto> Guncelle(Guid id, CalisanGuncelleIstegi istek, CancellationToken iptal) =>
        mediator.Send(new CalisanGuncelleKomutu(id, istek.DepartmanId, istek.Aktif), iptal);
}
