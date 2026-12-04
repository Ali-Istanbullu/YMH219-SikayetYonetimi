using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.Application.Kimlik;

// Hesap ve oturum islemleri. Uygulamasi Infrastructure'da (ASP.NET Core Identity + JWT + mail).
// Beklenen hatalar: KimlikDogrulamaHatasi (401: yanlis sifre, kilitli, dogrulanmamis), DomainHatasi (409: gecersiz kod).
public interface IKimlikServisi
{
    // Vatandas kaydi; dogrulama maili gider. E-posta zaten kayitliysa da AYNI cevap (hesap var mi diye yoklanamasin).
    Task VatandasKaydetAsync(string adSoyad, string eposta, string sifre, CancellationToken iptal);

    Task EpostaDogrulaAsync(Guid kullaniciId, string kod, CancellationToken iptal);

    Task DogrulamaMailiniTekrarGonderAsync(string eposta, CancellationToken iptal);

    Task<OturumDto> GirisYapAsync(string eposta, string sifre, CancellationToken iptal);

    // Yenileme anahtari tek kullanimliktir: her yenilemede yenisi verilir, eskisi iptal olur (rotasyon).
    Task<OturumDto> OturumYenileAsync(string yenilemeAnahtari, CancellationToken iptal);

    Task CikisYapAsync(string yenilemeAnahtari, CancellationToken iptal);

    // Hesap yoksa da ayni cevap; varsa sifre sifirlama maili gider.
    Task SifreSifirlamaIsteAsync(string eposta, CancellationToken iptal);

    // Sifre sifirlama ve calisanin ilk sifresini belirlemesi ayni yoldan (mail'deki kodla).
    Task SifreBelirleAsync(Guid kullaniciId, string kod, string yeniSifre, CancellationToken iptal);

    Task<CalisanDto> CalisanOlusturAsync(string adSoyad, string eposta, Guid departmanId, CancellationToken iptal);

    Task<IReadOnlyList<CalisanDto>> CalisanlariListeleAsync(CancellationToken iptal);

    // Pasif yapilan calisanin butun oturumlari kapatilir.
    Task<CalisanDto> CalisanGuncelleAsync(Guid calisanId, Guid departmanId, bool aktif, CancellationToken iptal);

    Task<KullaniciDto> KullaniciGetirAsync(Guid kullaniciId, CancellationToken iptal);
}
