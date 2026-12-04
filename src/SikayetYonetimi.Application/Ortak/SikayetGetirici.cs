using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Ortak;

internal static class SikayetGetirici
{
    public static async Task<Sikayet> GetirAsync(this ISikayetDeposu depo, Guid id, IKullaniciBaglami kullanici, CancellationToken iptal)
    {
        Sikayet sikayet = await depo.GetirAsync(id, iptal) ?? throw new BulunamadiHatasi("Şikayet bulunamadı.");
        Yetki.GorebilirMi(kullanici, sikayet);
        return sikayet;
    }
}
