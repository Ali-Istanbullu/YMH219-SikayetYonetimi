using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Ortak;

// Rol ve sahiplik kontrolleri tek yerde. API'de [Authorize(Roles=...)] ilk kapidir; burasi ikinci kapi
// (handler baska yerden cagrilsa da kural delinmesin) ve "kendi sikayeti / kendi departmani" gibi veriye bagli kurallar.
internal static class Yetki
{
    public static void RolOlmali(IKullaniciBaglami kullanici, params KullaniciRolu[] roller)
    {
        if (!roller.Contains(kullanici.Rol))
        {
            throw new YetkisizIslemHatasi("Bu işlem için yetkiniz yok.");
        }
    }

    // Vatandas kendi sikayetini, calisan kendi departmanindakini, admin hepsini gorur.
    public static void GorebilirMi(IKullaniciBaglami kullanici, Sikayet sikayet)
    {
        bool izinli = kullanici.Rol switch
        {
            KullaniciRolu.Vatandas => sikayet.VatandasId == kullanici.KullaniciId,
            KullaniciRolu.Calisan => kullanici.DepartmanId is not null && sikayet.DepartmanId == kullanici.DepartmanId,
            KullaniciRolu.Admin => true,
            _ => false
        };
        if (!izinli)
        {
            // Baskasinin sikayetinin VAR oldugunu da belli etmemek icin 404 (403 degil).
            throw new BulunamadiHatasi("Şikayet bulunamadı.");
        }
    }

    // Calisan sadece kendi departmanindaki sikayette islem yapar.
    public static void DepartmanCalisaniOlmali(IKullaniciBaglami kullanici, Sikayet sikayet)
    {
        RolOlmali(kullanici, KullaniciRolu.Calisan);
        GorebilirMi(kullanici, sikayet);
    }
}
