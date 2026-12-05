using System.ComponentModel;
using SikayetYonetimi.Contracts.Departmanlar;
using SikayetYonetimi.Contracts.Kimlik;
using SikayetYonetimi.Desktop.Core.Api;

namespace SikayetYonetimi.Desktop.Core.GorunumModelleri;

// Admin: calisan hesaplari. Acilan calisana sifre belirleme baglantisi maile gider (sifreyi kimse gormez).
// Pasiflestirilen ya da departmani degisen calisanin oturumlari sunucuda kapatilir.
public sealed class CalisanlarGorunumModeli(ApiIstemcisi api) : GorunumModeli
{
    public BindingList<CalisanDto> Calisanlar { get; } = [];
    public List<DepartmanDto> Departmanlar { get; private set; } = [];

    public Task<bool> YukleAsync() => CalistirAsync(async () =>
    {
        Task<List<CalisanDto>> calisanlar = api.CalisanlariListeleAsync();
        Task<List<DepartmanDto>> departmanlar = api.DepartmanlariListeleAsync(sadeceAktif: true);
        await Task.WhenAll(calisanlar, departmanlar);
        Departmanlar = await departmanlar;
        Degisti(nameof(Departmanlar));
        Doldur(await calisanlar);
    });

    public Task<bool> OlusturAsync(string adSoyad, string eposta, Guid? departmanId)
    {
        if (string.IsNullOrWhiteSpace(adSoyad) || string.IsNullOrWhiteSpace(eposta) || departmanId is null)
        {
            Hata = "Ad soyad, e-posta ve departman boş olamaz.";
            return Task.FromResult(false);
        }
        return CalistirAsync(async () =>
        {
            await api.CalisanOlusturAsync(adSoyad.Trim(), eposta.Trim(), departmanId.Value);
            Doldur(await api.CalisanlariListeleAsync());
        });
    }

    public Task<bool> GuncelleAsync(Guid id, Guid departmanId, bool aktif) => CalistirAsync(async () =>
    {
        await api.CalisanGuncelleAsync(id, departmanId, aktif);
        Doldur(await api.CalisanlariListeleAsync());
    });

    private void Doldur(IEnumerable<CalisanDto> liste)
    {
        Calisanlar.RaiseListChangedEvents = false;
        Calisanlar.Clear();
        foreach (CalisanDto c in liste) Calisanlar.Add(c);
        Calisanlar.RaiseListChangedEvents = true;
        Calisanlar.ResetBindings();
    }
}
