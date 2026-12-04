namespace SikayetYonetimi.Application.Ortak;

// Istegi yapan kullanici (API'de JWT'den doldurulur). Handler'lar yetkiyi buradan kontrol eder:
// vatandas sadece kendi sikayetini, calisan sadece kendi departmanini gorur.
public interface IKullaniciBaglami
{
    Guid KullaniciId { get; }
    KullaniciRolu Rol { get; }
    Guid? DepartmanId { get; }   // sadece calisanda dolu
}
