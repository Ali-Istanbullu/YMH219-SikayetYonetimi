using MediatR;
using SikayetYonetimi.Contracts.Departmanlar;

namespace SikayetYonetimi.Application.Departmanlar;

// Admin: Id bos ise yeni departman, dolu ise ad/aktiflik guncellemesi.
public sealed record DepartmanKaydetKomutu(Guid? Id, string Ad, bool Aktif = true) : IRequest<DepartmanDto>;
