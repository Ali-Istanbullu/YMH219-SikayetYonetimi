using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SikayetYonetimi.Application.Sikayetler;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Contracts.YapayZeka;
using SikayetYonetimi.Infrastructure.Kimlik;

namespace SikayetYonetimi.Api.Controllers;

/// <summary>Vatandasin sikayet metnini yapay zekaya analiz ettirmesi (kayan 24 saatte 3 hak).</summary>
[ApiController]
[Route("api/v1/sikayet-analizleri")]
[Authorize(Roles = Roller.Vatandas)]
[Produces("application/json")]
public sealed class SikayetAnalizleriController(ISender mediator) : ControllerBase
{
    /// <summary>Metni analiz et: kisisel veriler maskelenir, duzeltilmis metin + oncelik + departman onerisi doner.</summary>
    /// <remarks>Hak bittiyse 429, yapay zeka calismiyorsa 503 (hak dusmez). Iki durumda da sikayet AI'siz gonderilebilir.</remarks>
    [HttpPost]
    [ProducesResponseType<AnalizSonucuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public Task<AnalizSonucuDto> AnalizEt(SikayetAnalizIstegi istek, CancellationToken iptal) =>
        mediator.Send(new SikayetAnalizEtKomutu(istek.Metin), iptal);

    /// <summary>Kalan hak ve (hak bittiyse) yenilenme zamani.</summary>
    [HttpGet("kota")]
    [ProducesResponseType<KotaDurumuDto>(StatusCodes.Status200OK)]
    public Task<KotaDurumuDto> Kota(CancellationToken iptal) => mediator.Send(new KotaDurumuSorgusu(), iptal);
}
