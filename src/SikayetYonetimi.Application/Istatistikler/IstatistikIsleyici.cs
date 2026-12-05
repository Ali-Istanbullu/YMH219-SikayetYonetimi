using MediatR;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Contracts.Istatistik;
using SikayetYonetimi.Domain.Departmanlar;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Istatistikler;

// Admin paneli: departman basina acik/cozulen, ortalama cozum suresi ve yapay zekanin oto-cozum orani
// (oto-cozum orani = oto-cozumle kapanan / butun cozulen sikayetler).
internal sealed class IstatistikIsleyici(IKullaniciBaglami kullanici, ISikayetDeposu sikayetler, IDepartmanDeposu departmanlar)
    : IRequestHandler<IstatistikSorgusu, IstatistikDto>
{
    public async Task<IstatistikDto> Handle(IstatistikSorgusu sorgu, CancellationToken iptal)
    {
        Yetki.RolOlmali(kullanici, KullaniciRolu.Admin);
        IReadOnlyList<SikayetSayimi> sayimlar = await sikayetler.SayimlariGetirAsync(iptal);
        Dictionary<Guid, string> adlar = (await departmanlar.ListeleAsync(sadeceAktif: false, iptal)).ToDictionary(d => d.Id, d => d.Ad);

        int Topla(Func<SikayetSayimi, bool> kosul) => sayimlar.Where(kosul).Sum(s => s.Adet);
        int cozulen = Topla(s => s.Durum == SikayetDurumu.Cozuldu);
        int otoCozumle = Topla(s => s.CozumSekli == CozumSekli.OtoCozum);

        List<DepartmanIstatistigiDto> departmanBazinda = [.. sayimlar
            .Where(s => s.DepartmanId is not null)
            .GroupBy(s => s.DepartmanId!.Value)
            .Select(g =>
            {
                int acik = g.Where(s => s.Durum != SikayetDurumu.Cozuldu).Sum(s => s.Adet);
                int cozulmus = g.Where(s => s.Durum == SikayetDurumu.Cozuldu).Sum(s => s.Adet);
                double toplamSaat = g.Where(s => s.Durum == SikayetDurumu.Cozuldu).Sum(s => s.ToplamCozumSaati);
                return new DepartmanIstatistigiDto(g.Key, adlar.GetValueOrDefault(g.Key, "(silinmiş)"), acik, cozulmus,
                    cozulmus > 0 ? Math.Round(toplamSaat / cozulmus, 1) : null);
            })
            .OrderBy(d => d.DepartmanAdi)];

        return new IstatistikDto(
            ToplamSikayet: Topla(_ => true),
            ToplamCozulen: cozulen,
            Yonlendirilmemis: Topla(s => s.Durum == SikayetDurumu.Yonlendirilmemis),
            OtoCozumBekleyen: Topla(s => s.Durum == SikayetDurumu.OtoCozumBekliyor),
            OtoCozumleKapanan: otoCozumle,
            OtoCozumOrani: cozulen > 0 ? Math.Round((double)otoCozumle / cozulen, 3) : 0,
            Departmanlar: departmanBazinda);
    }
}
