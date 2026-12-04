using MediatR;
using SikayetYonetimi.Contracts.Istatistik;

namespace SikayetYonetimi.Application.Istatistikler;

public sealed record IstatistikSorgusu : IRequest<IstatistikDto>;
