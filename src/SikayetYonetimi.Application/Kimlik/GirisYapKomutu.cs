using MediatR;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.Application.Kimlik;

// E-posta + sifre ile giris; erisim (15 dk) ve yenileme (14 gun) anahtari doner.
public sealed record GirisYapKomutu(string Eposta, string Sifre) : IRequest<OturumDto>;
