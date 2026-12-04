using MediatR;
using SikayetYonetimi.Contracts.Departmanlar;

namespace SikayetYonetimi.Application.Departmanlar;

// Calisan (aktarma hedefi secmek icin, sadece aktifler) ve admin (hepsi) kullanir.
public sealed record DepartmanlarSorgusu(bool SadeceAktif = true) : IRequest<IReadOnlyList<DepartmanDto>>;
