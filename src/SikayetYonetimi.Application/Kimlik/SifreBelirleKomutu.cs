using MediatR;

namespace SikayetYonetimi.Application.Kimlik;

// Sifre sifirlama ve calisanin ilk sifresi (mail'deki baglantidan).
public sealed record SifreBelirleKomutu(Guid KullaniciId, string Kod, string YeniSifre) : IRequest;
