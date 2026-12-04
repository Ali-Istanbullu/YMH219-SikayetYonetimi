using MediatR;

namespace SikayetYonetimi.Application.Sikayetler;

// Admin: yonlendirilmemis (ya da baska departmandaki) sikayeti bir departmana atar.
public sealed record DepartmanaAtaKomutu(Guid SikayetId, Guid DepartmanId) : IRequest;
