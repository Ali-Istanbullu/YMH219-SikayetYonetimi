using MediatR;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.Application.Kimlik;

public sealed record CalisanlarSorgusu : IRequest<IReadOnlyList<CalisanDto>>;
