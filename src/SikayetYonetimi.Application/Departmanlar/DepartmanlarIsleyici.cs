using MediatR;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Contracts.Departmanlar;

namespace SikayetYonetimi.Application.Departmanlar;

internal sealed class DepartmanlarIsleyici(IKullaniciBaglami kullanici, IDepartmanDeposu departmanlar)
    : IRequestHandler<DepartmanlarSorgusu, IReadOnlyList<DepartmanDto>>
{
    public async Task<IReadOnlyList<DepartmanDto>> Handle(DepartmanlarSorgusu sorgu, CancellationToken iptal)
    {
        Yetki.RolOlmali(kullanici, KullaniciRolu.Calisan, KullaniciRolu.Admin);
        bool sadeceAktif = sorgu.SadeceAktif || kullanici.Rol != KullaniciRolu.Admin;   // pasifleri sadece admin gorur
        return [.. (await departmanlar.ListeleAsync(sadeceAktif, iptal)).OrderBy(d => d.Ad).Select(d => new DepartmanDto(d.Id, d.Ad, d.Aktif))];
    }
}
