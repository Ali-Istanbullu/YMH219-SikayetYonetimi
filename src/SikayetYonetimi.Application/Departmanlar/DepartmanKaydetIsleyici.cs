using MediatR;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Contracts.Departmanlar;
using SikayetYonetimi.Domain.Departmanlar;
using SikayetYonetimi.Domain.Ortak;

namespace SikayetYonetimi.Application.Departmanlar;

internal sealed class DepartmanKaydetIsleyici(IKullaniciBaglami kullanici, IDepartmanDeposu departmanlar, IIslemBirimi islemBirimi)
    : IRequestHandler<DepartmanKaydetKomutu, DepartmanDto>
{
    public async Task<DepartmanDto> Handle(DepartmanKaydetKomutu komut, CancellationToken iptal)
    {
        Yetki.RolOlmali(kullanici, KullaniciRolu.Admin);
        if (await departmanlar.AdVarMiAsync(komut.Ad.Trim(), komut.Id, iptal))
        {
            throw new DomainHatasi($"'{komut.Ad.Trim()}' adında bir departman zaten var.");
        }

        Departman departman;
        if (komut.Id is { } id)
        {
            departman = await departmanlar.GetirAsync(id, iptal) ?? throw new BulunamadiHatasi("Departman bulunamadı.");
            departman.AdiDegistir(komut.Ad);
        }
        else
        {
            departman = Departman.Olustur(komut.Ad);
            departmanlar.Ekle(departman);
        }
        if (komut.Aktif)
        {
            departman.Aktiflestir();
        }
        else
        {
            departman.Pasiflestir();
        }
        await islemBirimi.KaydetAsync(iptal);
        return new DepartmanDto(departman.Id, departman.Ad, departman.Aktif);
    }
}
