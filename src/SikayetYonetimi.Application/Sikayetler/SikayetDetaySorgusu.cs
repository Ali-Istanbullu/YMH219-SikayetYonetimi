using MediatR;
using SikayetYonetimi.Contracts.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

public sealed record SikayetDetaySorgusu(Guid SikayetId) : IRequest<SikayetDetayDto>;
