using MediatR;

namespace SikayetYonetimi.Application.Kimlik;

// Yenileme anahtari iptal edilir.
public sealed record CikisYapKomutu(string YenilemeAnahtari) : IRequest;
