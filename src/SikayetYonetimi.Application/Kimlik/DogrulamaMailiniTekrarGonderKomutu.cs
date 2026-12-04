using MediatR;

namespace SikayetYonetimi.Application.Kimlik;

// Dogrulama maili gelmediyse tekrar gonderir.
public sealed record DogrulamaMailiniTekrarGonderKomutu(string Eposta) : IRequest;
