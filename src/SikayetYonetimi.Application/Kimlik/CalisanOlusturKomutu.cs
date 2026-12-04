using MediatR;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.Application.Kimlik;

// Admin calisan hesabi acar; calisana sifre belirleme baglantisi mail gider.
public sealed record CalisanOlusturKomutu(string AdSoyad, string Eposta, Guid DepartmanId) : IRequest<CalisanDto>;
