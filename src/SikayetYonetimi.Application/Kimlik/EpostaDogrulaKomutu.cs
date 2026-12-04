using MediatR;

namespace SikayetYonetimi.Application.Kimlik;

// Mail'deki dogrulama baglantisi.
public sealed record EpostaDogrulaKomutu(Guid KullaniciId, string Kod) : IRequest;
