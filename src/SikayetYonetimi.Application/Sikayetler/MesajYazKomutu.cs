using MediatR;
using SikayetYonetimi.Contracts.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

// Vatandas ya da departman calisani sikayet altina mesaj yazar.
public sealed record MesajYazKomutu(Guid SikayetId, string Metin) : IRequest<MesajDto>;
