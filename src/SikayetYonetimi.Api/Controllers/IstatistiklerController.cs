using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SikayetYonetimi.Application.Istatistikler;
using SikayetYonetimi.Contracts.Istatistik;
using SikayetYonetimi.Infrastructure.Kimlik;

namespace SikayetYonetimi.Api.Controllers;

/// <summary>Admin istatistigi: departman basina acik/cozulen, ortalama cozum suresi, oto-cozum orani.</summary>
[ApiController]
[Route("api/v1/istatistikler")]
[Authorize(Roles = Roller.Admin)]
[Produces("application/json")]
public sealed class IstatistiklerController(ISender mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IstatistikDto>(StatusCodes.Status200OK)]
    public Task<IstatistikDto> Getir(CancellationToken iptal) => mediator.Send(new IstatistikSorgusu(), iptal);
}
