using MediatR;
using SikayetYonetimi.Contracts.YapayZeka;

namespace SikayetYonetimi.Application.Sikayetler;

public sealed record KotaDurumuSorgusu : IRequest<KotaDurumuDto>;
