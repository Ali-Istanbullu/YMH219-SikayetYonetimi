using SikayetYonetimi.Application.Kimlik;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.UnitTests.Sahteler;

// Kimlik islemleri gercek ASP.NET Core Identity ile smoke testlerinde (PostgreSQL) denenir. Birim testlerinde sadece
// DI kaydi tamam olsun diye var; cagrilirsa test yanlis yeri deniyor demektir.
public sealed class SahteKimlikServisi : IKimlikServisi
{
    private static NotSupportedException Yok() => new("Kimlik islemleri smoke testlerinde denenir.");

    public Task VatandasKaydetAsync(string adSoyad, string eposta, string sifre, CancellationToken iptal) => throw Yok();
    public Task EpostaDogrulaAsync(Guid kullaniciId, string kod, CancellationToken iptal) => throw Yok();
    public Task DogrulamaMailiniTekrarGonderAsync(string eposta, CancellationToken iptal) => throw Yok();
    public Task<OturumDto> GirisYapAsync(string eposta, string sifre, CancellationToken iptal) => throw Yok();
    public Task<OturumDto> OturumYenileAsync(string yenilemeAnahtari, CancellationToken iptal) => throw Yok();
    public Task CikisYapAsync(string yenilemeAnahtari, CancellationToken iptal) => throw Yok();
    public Task SifreSifirlamaIsteAsync(string eposta, CancellationToken iptal) => throw Yok();
    public Task SifreBelirleAsync(Guid kullaniciId, string kod, string yeniSifre, CancellationToken iptal) => throw Yok();
    public Task<CalisanDto> CalisanOlusturAsync(string adSoyad, string eposta, Guid departmanId, CancellationToken iptal) => throw Yok();
    public Task<IReadOnlyList<CalisanDto>> CalisanlariListeleAsync(CancellationToken iptal) => throw Yok();
    public Task<CalisanDto> CalisanGuncelleAsync(Guid calisanId, Guid departmanId, bool aktif, CancellationToken iptal) => throw Yok();
    public Task<KullaniciDto> KullaniciGetirAsync(Guid kullaniciId, CancellationToken iptal) => throw Yok();
}
