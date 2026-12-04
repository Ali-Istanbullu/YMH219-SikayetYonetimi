using MediatR;

namespace SikayetYonetimi.Application.Sikayetler;

// Calisan kendi departmanindaki sikayeti sebep yazarak baska (aktif) departmana aktarir.
public sealed record AktarKomutu(Guid SikayetId, Guid YeniDepartmanId, string Sebep) : IRequest;
