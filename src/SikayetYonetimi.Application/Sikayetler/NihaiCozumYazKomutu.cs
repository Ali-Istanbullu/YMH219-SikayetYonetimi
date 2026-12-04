using MediatR;

namespace SikayetYonetimi.Application.Sikayetler;

// Departman calisani nihai cozumu yazar: sikayet kapanir, vatandasa mail gider.
public sealed record NihaiCozumYazKomutu(Guid SikayetId, string Metin) : IRequest;
