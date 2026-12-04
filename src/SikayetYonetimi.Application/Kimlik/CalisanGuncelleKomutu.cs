using MediatR;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.Application.Kimlik;

// Admin calisanin departmanini degistirir ya da pasif yapar.
public sealed record CalisanGuncelleKomutu(Guid CalisanId, Guid DepartmanId, bool Aktif) : IRequest<CalisanDto>;
