namespace SikayetYonetimi.Infrastructure.Kimlik;

// Oturum yenileme anahtari. Anahtarin kendisi SAKLANMAZ, sadece SHA-256 ozeti (veritabani calinsa da kullanilamaz).
// Rotasyon: her yenilemede yenisi verilir, eskisi YerineGecenId ile isaretlenip iptal edilir. Yerine yenisi verilmis bir
// anahtar tekrar kullanilirsa calinmis sayilir ve o kullanicinin butun anahtarlari iptal edilir.
public sealed class YenilemeAnahtari
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid KullaniciId { get; set; }
    public string Ozet { get; set; } = "";
    public DateTimeOffset OlusturmaZamani { get; set; }
    public DateTimeOffset SonKullanma { get; set; }
    public DateTimeOffset? IptalZamani { get; set; }
    public Guid? YerineGecenId { get; set; }

    public bool GecerliMi(DateTimeOffset simdi) => IptalZamani is null && simdi < SonKullanma;
}
