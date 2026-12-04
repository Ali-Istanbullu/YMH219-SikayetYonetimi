using Microsoft.EntityFrameworkCore;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Domain.Departmanlar;
using SikayetYonetimi.Infrastructure.Veritabani;

namespace SikayetYonetimi.Infrastructure.Depolar;

internal sealed class DepartmanDeposu(UygulamaVeritabani vt) : IDepartmanDeposu
{
    public Task<Departman?> GetirAsync(Guid id, CancellationToken iptal) => vt.Departmanlar.FirstOrDefaultAsync(d => d.Id == id, iptal);

    public async Task<IReadOnlyList<Departman>> ListeleAsync(bool sadeceAktif, CancellationToken iptal) =>
        await vt.Departmanlar.Where(d => !sadeceAktif || d.Aktif).OrderBy(d => d.Ad).ToListAsync(iptal);

    // Turkce buyuk/kucuk harf (I/ı, İ/i) PostgreSQL'in lower() fonksiyonunda dogru calismayabilir; departman sayisi
    // azdir (onlarca), karsilastirma bellekte Turkce kulturle yapilir.
    public async Task<bool> AdVarMiAsync(string ad, Guid? haricId, CancellationToken iptal)
    {
        List<string> adlar = await vt.Departmanlar.Where(d => d.Id != haricId).Select(d => d.Ad).ToListAsync(iptal);
        return adlar.Any(a => string.Compare(a, ad, System.Globalization.CultureInfo.GetCultureInfo("tr-TR"),
            System.Globalization.CompareOptions.IgnoreCase) == 0);
    }

    public void Ekle(Departman departman) => vt.Departmanlar.Add(departman);
}
