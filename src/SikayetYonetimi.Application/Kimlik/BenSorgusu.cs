using MediatR;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.Application.Kimlik;

// Giris yapmis kullanicinin kendi bilgisi (masaustu acilista rolune gore arayuzu buradan kurar).
public sealed record BenSorgusu : IRequest<KullaniciDto>;
