using System.ComponentModel;
using SikayetYonetimi.Contracts.Departmanlar;
using SikayetYonetimi.Desktop.Core.Api;

namespace SikayetYonetimi.Desktop.Core.GorunumModelleri;

// Admin: departmanlar (pasifler dahil). Silme yok: gecmis bozulmasin, pasiflestirilir.
public sealed class DepartmanlarGorunumModeli(ApiIstemcisi api) : GorunumModeli
{
    public BindingList<DepartmanDto> Departmanlar { get; } = [];

    public Task<bool> YukleAsync() => CalistirAsync(async () => Doldur(await api.DepartmanlariListeleAsync(sadeceAktif: false)));

    public Task<bool> EkleAsync(string ad)
    {
        if (string.IsNullOrWhiteSpace(ad)) { Hata = "Departman adı boş olamaz."; return Task.FromResult(false); }
        return CalistirAsync(async () =>
        {
            await api.DepartmanEkleAsync(ad.Trim());
            Doldur(await api.DepartmanlariListeleAsync(sadeceAktif: false));
        });
    }

    public Task<bool> GuncelleAsync(Guid id, string ad, bool aktif)
    {
        if (string.IsNullOrWhiteSpace(ad)) { Hata = "Departman adı boş olamaz."; return Task.FromResult(false); }
        return CalistirAsync(async () =>
        {
            await api.DepartmanGuncelleAsync(id, ad.Trim(), aktif);
            Doldur(await api.DepartmanlariListeleAsync(sadeceAktif: false));
        });
    }

    private void Doldur(IEnumerable<DepartmanDto> liste)
    {
        Departmanlar.RaiseListChangedEvents = false;
        Departmanlar.Clear();
        foreach (DepartmanDto d in liste) Departmanlar.Add(d);
        Departmanlar.RaiseListChangedEvents = true;
        Departmanlar.ResetBindings();
    }
}
