using MediatR;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Contracts.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

internal sealed class SikayetlerIsleyici(IKullaniciBaglami kullanici, ISikayetDeposu sikayetler)
    : IRequestHandler<SikayetlerSorgusu, SayfaDto<SikayetOzetiDto>>
{
    public Task<SayfaDto<SikayetOzetiDto>> Handle(SikayetlerSorgusu sorgu, CancellationToken iptal)
    {
        SikayetFiltresi filtre = kullanici.Rol switch
        {
            KullaniciRolu.Vatandas => new SikayetFiltresi(VatandasId: kullanici.KullaniciId, Durum: sorgu.Durum),
            KullaniciRolu.Calisan => new SikayetFiltresi(
                DepartmanId: kullanici.DepartmanId ?? throw new YetkisizIslemHatasi("Departmanınız tanımlı değil; yöneticinize başvurun."),
                Durum: sorgu.Durum, OncelikOnce: true),
            KullaniciRolu.Admin => new SikayetFiltresi(DepartmanId: sorgu.DepartmanId, Durum: sorgu.Durum, OncelikOnce: true),
            _ => throw new YetkisizIslemHatasi("Bu işlem için yetkiniz yok.")
        };
        return sikayetler.ListeleAsync(filtre, sorgu.Sayfa, sorgu.SayfaBoyutu, iptal);
    }
}
