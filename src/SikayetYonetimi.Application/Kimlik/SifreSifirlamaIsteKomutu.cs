using MediatR;

namespace SikayetYonetimi.Application.Kimlik;

// 'Sifremi unuttum'. Hesap olsun olmasin ayni cevap.
public sealed record SifreSifirlamaIsteKomutu(string Eposta) : IRequest;
