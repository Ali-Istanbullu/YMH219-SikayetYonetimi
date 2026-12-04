using MediatR;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.Application.Kimlik;

// Erisim anahtarinin suresi dolunca yenileme anahtariyla yenisi alinir.
public sealed record OturumYenileKomutu(string YenilemeAnahtari) : IRequest<OturumDto>;
