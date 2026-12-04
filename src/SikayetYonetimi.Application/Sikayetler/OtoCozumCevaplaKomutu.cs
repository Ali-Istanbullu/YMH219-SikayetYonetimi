using MediatR;

namespace SikayetYonetimi.Application.Sikayetler;

// Vatandas oto-cozum onerisine cevap verir: Cozdu = true -> sikayet kapanir, false -> departmana duser.
public sealed record OtoCozumCevaplaKomutu(Guid SikayetId, bool Cozdu) : IRequest;
