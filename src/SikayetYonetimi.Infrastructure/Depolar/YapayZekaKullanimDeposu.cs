using Microsoft.EntityFrameworkCore;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Domain.YapayZeka;
using SikayetYonetimi.Infrastructure.Veritabani;

namespace SikayetYonetimi.Infrastructure.Depolar;

internal sealed class YapayZekaKullanimDeposu(UygulamaVeritabani vt) : IYapayZekaKullanimDeposu
{
    public Task<YapayZekaKullanimi?> GetirAsync(Guid id, CancellationToken iptal) =>
        vt.YapayZekaKullanimlari.FirstOrDefaultAsync(k => k.Id == id, iptal);

    public async Task<IReadOnlyList<DateTimeOffset>> ZamanlariGetirAsync(Guid kullaniciId, DateTimeOffset sonrasi, CancellationToken iptal) =>
        await vt.YapayZekaKullanimlari.AsNoTracking()
            .Where(k => k.KullaniciId == kullaniciId && k.Zaman > sonrasi).Select(k => k.Zaman).ToListAsync(iptal);

    public void Ekle(YapayZekaKullanimi kullanim) => vt.YapayZekaKullanimlari.Add(kullanim);

    // Tek SQL DELETE (kayitlar bellege yuklenmez).
    public Task<int> EskileriSilAsync(DateTimeOffset oncesi, CancellationToken iptal) =>
        vt.YapayZekaKullanimlari.Where(k => k.Zaman < oncesi).ExecuteDeleteAsync(iptal);
}
