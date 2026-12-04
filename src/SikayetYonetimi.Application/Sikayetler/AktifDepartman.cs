using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Domain.Departmanlar;
using SikayetYonetimi.Domain.Ortak;

namespace SikayetYonetimi.Application.Sikayetler;

internal static class AktifDepartman
{
    // Atama/aktarma hedefi var olmali ve aktif olmali (pasif departmana sikayet gitmez).
    public static async Task<Departman> GetirAsync(IDepartmanDeposu departmanlar, Guid id, CancellationToken iptal)
    {
        Departman departman = await departmanlar.GetirAsync(id, iptal) ?? throw new BulunamadiHatasi("Departman bulunamadı.");
        return departman.Aktif ? departman : throw new DomainHatasi($"'{departman.Ad}' departmanı pasif; şikayet gönderilemez.");
    }
}
