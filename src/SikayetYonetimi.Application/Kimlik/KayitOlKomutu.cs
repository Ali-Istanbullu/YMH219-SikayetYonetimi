using MediatR;

namespace SikayetYonetimi.Application.Kimlik;

// Vatandas kaydi (web). Dogrulama maili gider; dogrulanmadan giris yapilamaz.
public sealed record KayitOlKomutu(string AdSoyad, string Eposta, string Sifre) : IRequest;
