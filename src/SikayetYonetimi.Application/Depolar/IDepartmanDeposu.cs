using SikayetYonetimi.Domain.Departmanlar;

namespace SikayetYonetimi.Application.Depolar;

public interface IDepartmanDeposu
{
    Task<Departman?> GetirAsync(Guid id, CancellationToken iptal);

    Task<IReadOnlyList<Departman>> ListeleAsync(bool sadeceAktif, CancellationToken iptal);

    // Ad buyuk/kucuk harf duyarsiz ayni olan baska departman var mi (ayni ada iki departman olmasin).
    Task<bool> AdVarMiAsync(string ad, Guid? haricId, CancellationToken iptal);

    void Ekle(Departman departman);
}
