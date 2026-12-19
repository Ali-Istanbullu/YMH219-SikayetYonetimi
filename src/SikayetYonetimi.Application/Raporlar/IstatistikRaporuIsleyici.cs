using MediatR;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Raporlar;

// Rapor verisini hazirlar (sayilar, departman tablosu, sikayet listesi) ve PDF'e cevirtir.
// Liste en fazla EnFazlaSatir sikayet (en yeniler); sayilar ise araliktaki BUTUN sikayetlerden hesaplanir.
internal sealed class IstatistikRaporuIsleyici(IKullaniciBaglami kullanici, ISikayetDeposu sikayetler,
    IDepartmanDeposu departmanlar, IPdfRaporUretici uretici, ISaat saat)
    : IRequestHandler<IstatistikRaporuSorgusu, RaporDosyasi>
{
    public const int EnFazlaSatir = 2000;   // ~45 sayfa; daha uzun liste okunmaz, sayilar yine tam

    public async Task<RaporDosyasi> Handle(IstatistikRaporuSorgusu sorgu, CancellationToken iptal)
    {
        Yetki.RolOlmali(kullanici, KullaniciRolu.Admin);
        IReadOnlyList<RaporKaydi> kayitlar = await sikayetler.RaporKayitlariniGetirAsync(
            TurkiyeSaati.GunBaslangici(sorgu.Baslangic), TurkiyeSaati.GunBaslangici(sorgu.Bitis.AddDays(1)), iptal);
        Dictionary<Guid, string> adlar = (await departmanlar.ListeleAsync(sadeceAktif: false, iptal))
            .ToDictionary(d => d.Id, d => d.Ad);

        string DepartmanAdi(Guid? id) => id is { } d ? adlar.GetValueOrDefault(d, "(silinmiş)") : "—";
        static double? Ortalama(IEnumerable<RaporKaydi> liste)
        {
            double[] saatler = [.. liste.Where(k => k.Durum == SikayetDurumu.Cozuldu && k.Cozum is not null)
                .Select(k => (k.Cozum!.Value - k.Olusturma).TotalHours)];
            return saatler.Length > 0 ? Math.Round(saatler.Average(), 1) : null;
        }

        int cozulen = kayitlar.Count(k => k.Durum == SikayetDurumu.Cozuldu);
        int otoCozumle = kayitlar.Count(k => k.CozumSekli == CozumSekli.OtoCozum);

        List<RaporDepartmanSatiri> departmanSatirlari = [.. kayitlar
            .Where(k => k.DepartmanId is not null)
            .GroupBy(k => k.DepartmanId)
            .Select(g => new RaporDepartmanSatiri(DepartmanAdi(g.Key), g.Count(),
                g.Count(k => k.Durum != SikayetDurumu.Cozuldu), g.Count(k => k.Durum == SikayetDurumu.Cozuldu), Ortalama(g)))
            .OrderByDescending(d => d.Toplam).ThenBy(d => d.Departman, StringComparer.CurrentCulture)];

        List<RaporSikayetSatiri> liste = [.. kayitlar
            .OrderByDescending(k => k.Olusturma)
            .Take(EnFazlaSatir)
            .Select(k => new RaporSikayetSatiri(TurkiyeSaati.Cevir(k.Olusturma), k.Baslik, DepartmanAdi(k.DepartmanId),
                k.Durum, k.Oncelik, k.CozumSekli, k.Cozum is { } c ? TurkiyeSaati.Cevir(c) : null))];

        var veri = new IstatistikRaporuVerisi(
            sorgu.Baslangic, sorgu.Bitis, TurkiyeSaati.Cevir(saat.Simdi),
            ToplamSikayet: kayitlar.Count,
            Cozulen: cozulen,
            Acik: kayitlar.Count - cozulen,
            Yonlendirilmemis: kayitlar.Count(k => k.Durum == SikayetDurumu.Yonlendirilmemis),
            OtoCozumBekleyen: kayitlar.Count(k => k.Durum == SikayetDurumu.OtoCozumBekliyor),
            YuksekOncelikli: kayitlar.Count(k => k.Oncelik == Oncelik.Yuksek),
            OtoCozumleKapanan: otoCozumle,
            OtoCozumOrani: cozulen > 0 ? (double)otoCozumle / cozulen : 0,
            OrtalamaCozumSaati: Ortalama(kayitlar),
            Departmanlar: departmanSatirlari,
            Sikayetler: liste,
            ListeKesildi: kayitlar.Count > EnFazlaSatir);

        return new RaporDosyasi($"sikayet-raporu-{sorgu.Baslangic:yyyyMMdd}-{sorgu.Bitis:yyyyMMdd}.pdf",
            uretici.IstatistikRaporu(veri));
    }
}
