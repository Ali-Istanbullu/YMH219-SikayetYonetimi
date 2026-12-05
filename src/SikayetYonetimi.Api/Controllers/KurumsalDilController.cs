using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SikayetYonetimi.Application.Sikayetler;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Contracts.YapayZeka;
using SikayetYonetimi.Infrastructure.Kimlik;

namespace SikayetYonetimi.Api.Controllers;

/// <summary>Calisanin cevabini yapay zekayla kurumsal dile cevirme (calisan gorup onaylar; kendiliginden gonderilmez).</summary>
[ApiController]
[Route("api/v1/kurumsal-dil-cevirileri")]
[Authorize(Roles = Roller.Calisan)]
[Produces("application/json")]
public sealed class KurumsalDilController(ISender mediator) : ControllerBase
{
    /// <summary>Metni cevir. Yapay zeka calismiyorsa 503.</summary>
    [HttpPost]
    [ProducesResponseType<KurumsalCevapDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public Task<KurumsalCevapDto> Cevir(KurumsalDilIstegi istek, CancellationToken iptal) =>
        mediator.Send(new KurumsalDileCevirKomutu(istek.Metin), iptal);
}
