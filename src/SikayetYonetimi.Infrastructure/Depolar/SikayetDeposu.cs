using Microsoft.EntityFrameworkCore;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Domain.Sikayetler;
using SikayetYonetimi.Infrastructure.Veritabani;

namespace SikayetYonetimi.Infrastructure.Depolar;

internal sealed class SikayetDeposu(UygulamaVeritabani vt) : ISikayetDeposu
{
    // Tek sikayet: mesaj, ek ve hareketleriyle (AsSplitQuery: uc koleksiyonun carpimi tek buyuk sorgu olmasin).
    private IQueryable<Sikayet> Tam => vt.Sikayetler
        .Include(s => s.Mesajlar).Include(s => s.Ekler).Include(s => s.Hareketler).AsSplitQuery();

    public Task<Sikayet?> GetirAsync(Guid id, CancellationToken iptal) => Tam.FirstOrDefaultAsync(s => s.Id == id, iptal);

    public void Ekle(Sikayet sikayet) => vt.Sikayetler.Add(sikayet);

    public void Sil(Sikayet sikayet) => vt.Sikayetler.Remove(sikayet);

    public async Task<SayfaDto<SikayetOzetiDto>> ListeleAsync(SikayetFiltresi f, int sayfa, int sayfaBoyutu, CancellationToken iptal)
    {
        IQueryable<Sikayet> sorgu = vt.Sikayetler.AsNoTracking();
        if (f.VatandasId is { } vatandas)
        {
            sorgu = sorgu.Where(s => s.VatandasId == vatandas);
        }
        if (f.DepartmanId is { } departman)
        {
            sorgu = sorgu.Where(s => s.DepartmanId == departman);
        }
        if (f.Durum is { } durum)
        {
            sorgu = sorgu.Where(s => s.Durum == durum);
        }
        if (f.SadeceAcik)
        {
            sorgu = sorgu.Where(s => s.Durum != SikayetDurumu.Cozuldu);
        }

        int toplam = await sorgu.CountAsync(iptal);
        IOrderedQueryable<Sikayet> sirali = f.OncelikOnce
            ? sorgu.OrderByDescending(s => s.Oncelik == Oncelik.Yuksek).ThenByDescending(s => s.OlusturmaZamani)
            : sorgu.OrderByDescending(s => s.OlusturmaZamani);
        List<SikayetOzetiDto> ogeler = await sirali
            .Skip((sayfa - 1) * sayfaBoyutu).Take(sayfaBoyutu)
            .Select(s => new SikayetOzetiDto(s.Id, s.Baslik, s.Durum.ToString(), s.Oncelik.ToString(), s.DepartmanId,
                vt.Departmanlar.Where(d => d.Id == s.DepartmanId).Select(d => d.Ad).FirstOrDefault(),
                s.OlusturmaZamani, s.CozumZamani))
            .ToListAsync(iptal);
        return new SayfaDto<SikayetOzetiDto>(ogeler, sayfa, sayfaBoyutu, toplam);
    }

    public async Task<IReadOnlyList<Sikayet>> OtoCozumZamaniDolanlariGetirAsync(DateTimeOffset oncesi, int enFazla, CancellationToken iptal) =>
        await Tam.Where(s => s.Durum == SikayetDurumu.OtoCozumBekliyor && s.OlusturmaZamani <= oncesi)
            .OrderBy(s => s.OlusturmaZamani).Take(enFazla).ToListAsync(iptal);

    public async Task<IReadOnlyList<Sikayet>> SilinecekleriGetirAsync(DateTimeOffset cozumOncesi, int enFazla, CancellationToken iptal) =>
        await Tam.Where(s => s.Durum == SikayetDurumu.Cozuldu && s.CozumZamani <= cozumOncesi)
            .OrderBy(s => s.CozumZamani).Take(enFazla).ToListAsync(iptal);

    // Sayimlar veritabaninda gruplanir. Cozum sureleri icin sadece cozulmus sikayetlerin iki zamani okunup bellekte
    // toplanir: saglayiciya ozel tarih fonksiyonu gerekmez (cozulmusler 90 gun sonra silindigi icin sayi sinirli).
    // Npgsql timestamptz parametrelerini sadece UTC kabul eder: aralik UTC'ye cevrilir.
    public async Task<IReadOnlyList<RaporKaydi>> RaporKayitlariniGetirAsync(DateTimeOffset baslangic, DateTimeOffset bitis,
        CancellationToken iptal)
    {
        DateTimeOffset bas = baslangic.ToUniversalTime();
        DateTimeOffset son = bitis.ToUniversalTime();
        return await vt.Sikayetler.AsNoTracking()
            .Where(s => s.OlusturmaZamani >= bas && s.OlusturmaZamani < son)
            .Select(s => new RaporKaydi(s.Baslik, s.DepartmanId, s.Durum, s.Oncelik, s.CozumSekli, s.OlusturmaZamani, s.CozumZamani))
            .ToListAsync(iptal);
    }

    public async Task<IReadOnlyList<SikayetSayimi>> SayimlariGetirAsync(CancellationToken iptal)
    {
        var gruplar = await vt.Sikayetler.AsNoTracking()
            .GroupBy(s => new { s.DepartmanId, s.Durum, s.CozumSekli })
            .Select(g => new { g.Key.DepartmanId, g.Key.Durum, g.Key.CozumSekli, Adet = g.Count() })
            .ToListAsync(iptal);
        var cozulenler = await vt.Sikayetler.AsNoTracking()
            .Where(s => s.CozumZamani != null)
            .Select(s => new { s.DepartmanId, s.Durum, s.CozumSekli, s.OlusturmaZamani, CozumZamani = s.CozumZamani!.Value })
            .ToListAsync(iptal);
        return [.. gruplar.Select(g => new SikayetSayimi(g.DepartmanId, g.Durum, g.CozumSekli, g.Adet,
            cozulenler.Where(c => c.DepartmanId == g.DepartmanId && c.Durum == g.Durum && c.CozumSekli == g.CozumSekli)
                .Sum(c => (c.CozumZamani - c.OlusturmaZamani).TotalHours)))];
    }
}
