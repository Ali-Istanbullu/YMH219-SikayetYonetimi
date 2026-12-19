using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.UnitTests.Sahteler;

public sealed class SahteSikayetDeposu : ISikayetDeposu
{
    public List<Sikayet> Kayitlar { get; } = [];

    public Task<Sikayet?> GetirAsync(Guid id, CancellationToken iptal) => Task.FromResult(Kayitlar.FirstOrDefault(s => s.Id == id));

    public void Ekle(Sikayet sikayet) => Kayitlar.Add(sikayet);

    public void Sil(Sikayet sikayet) => Kayitlar.Remove(sikayet);

    public SikayetFiltresi? SonFiltre { get; private set; }

    public Task<SayfaDto<SikayetOzetiDto>> ListeleAsync(SikayetFiltresi f, int sayfa, int sayfaBoyutu, CancellationToken iptal)
    {
        SonFiltre = f;
        List<Sikayet> uyanlar = [.. Kayitlar
            .Where(s => f.VatandasId is null || s.VatandasId == f.VatandasId)
            .Where(s => f.DepartmanId is null || s.DepartmanId == f.DepartmanId)
            .Where(s => f.Durum is null || s.Durum == f.Durum)
            .Where(s => !f.SadeceAcik || s.Durum != SikayetDurumu.Cozuldu)
            .OrderByDescending(s => f.OncelikOnce && s.Oncelik == Oncelik.Yuksek)
            .ThenByDescending(s => s.OlusturmaZamani)];
        List<SikayetOzetiDto> sayfadakiler = [.. uyanlar.Skip((sayfa - 1) * sayfaBoyutu).Take(sayfaBoyutu)
            .Select(s => new SikayetOzetiDto(s.Id, s.Baslik, s.Durum.ToString(), s.Oncelik.ToString(), s.DepartmanId, null,
                s.OlusturmaZamani, s.CozumZamani))];
        return Task.FromResult(new SayfaDto<SikayetOzetiDto>(sayfadakiler, sayfa, sayfaBoyutu, uyanlar.Count));
    }

    public Task<IReadOnlyList<Sikayet>> OtoCozumZamaniDolanlariGetirAsync(DateTimeOffset oncesi, int enFazla, CancellationToken iptal) =>
        Task.FromResult<IReadOnlyList<Sikayet>>([.. Kayitlar
            .Where(s => s.Durum == SikayetDurumu.OtoCozumBekliyor && s.OlusturmaZamani <= oncesi).Take(enFazla)]);

    public Task<IReadOnlyList<Sikayet>> SilinecekleriGetirAsync(DateTimeOffset cozumOncesi, int enFazla, CancellationToken iptal) =>
        Task.FromResult<IReadOnlyList<Sikayet>>([.. Kayitlar
            .Where(s => s.Durum == SikayetDurumu.Cozuldu && s.CozumZamani <= cozumOncesi).Take(enFazla)]);

    public Task<IReadOnlyList<SikayetSayimi>> SayimlariGetirAsync(CancellationToken iptal) =>
        Task.FromResult<IReadOnlyList<SikayetSayimi>>([.. Kayitlar
            .GroupBy(s => (s.DepartmanId, s.Durum, s.CozumSekli))
            .Select(g => new SikayetSayimi(g.Key.DepartmanId, g.Key.Durum, g.Key.CozumSekli, g.Count(),
                g.Sum(s => s.CozumZamani is { } c ? (c - s.OlusturmaZamani).TotalHours : 0)))]);

    public Task<IReadOnlyList<RaporKaydi>> RaporKayitlariniGetirAsync(DateTimeOffset baslangic, DateTimeOffset bitis, CancellationToken iptal) =>
        Task.FromResult<IReadOnlyList<RaporKaydi>>([.. Kayitlar
            .Where(s => s.OlusturmaZamani >= baslangic && s.OlusturmaZamani < bitis)
            .Select(s => new RaporKaydi(s.Baslik, s.DepartmanId, s.Durum, s.Oncelik, s.CozumSekli, s.OlusturmaZamani, s.CozumZamani))]);
}
