using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Domain.Departmanlar;

namespace SikayetYonetimi.UnitTests.Sahteler;

public sealed class SahteDepartmanDeposu : IDepartmanDeposu
{
    public List<Departman> Kayitlar { get; } = [];

    public Departman Ekle(string ad)
    {
        Departman d = Departman.Olustur(ad);
        Kayitlar.Add(d);
        return d;
    }

    public Task<Departman?> GetirAsync(Guid id, CancellationToken iptal) => Task.FromResult(Kayitlar.FirstOrDefault(d => d.Id == id));

    public Task<IReadOnlyList<Departman>> ListeleAsync(bool sadeceAktif, CancellationToken iptal) =>
        Task.FromResult<IReadOnlyList<Departman>>([.. Kayitlar.Where(d => !sadeceAktif || d.Aktif)]);

    public Task<bool> AdVarMiAsync(string ad, Guid? haricId, CancellationToken iptal) =>
        Task.FromResult(Kayitlar.Any(d => d.Id != haricId && string.Equals(d.Ad, ad, StringComparison.CurrentCultureIgnoreCase)));

    void IDepartmanDeposu.Ekle(Departman departman) => Kayitlar.Add(departman);
}
