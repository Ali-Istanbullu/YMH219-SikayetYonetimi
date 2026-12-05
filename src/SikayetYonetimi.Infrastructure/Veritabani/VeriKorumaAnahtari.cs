namespace SikayetYonetimi.Infrastructure.Veritabani;

// ASP.NET Data Protection anahtari (mail baglantilarindaki kodlari imzalar). Veritabaninda: sunucunun diski kalici
// olmadigi icin (Render), yeniden baslayinca anahtar degisirse gonderilmis dogrulama/sifre baglantilari bozulurdu.
public sealed class VeriKorumaAnahtari
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public string Xml { get; set; } = "";
}
