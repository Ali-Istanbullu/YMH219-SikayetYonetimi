namespace SikayetYonetimi.Infrastructure.Mail;

// "Smtp" bolumu (Mail:Saglayici = Smtp iken; varsayilan). Gelistirmede Mailpit (localhost:1025, sifresiz, TLS yok); uretimde gercek sunucu.
// Sifre SIRDIR: appsettings'e yazilmaz (user-secrets / Smtp__Sifre ortam degiskeni).
public sealed class SmtpAyarlari
{
    public const string Bolum = "Smtp";

    public string Sunucu { get; set; } = "localhost";
    public int Port { get; set; } = 1025;
    public bool Tls { get; set; }
    public string? KullaniciAdi { get; set; }
    public string? Sifre { get; set; }
    public string GonderenAdres { get; set; } = "sikayet@localhost";
    public string GonderenAd { get; set; } = "Şikayet Yönetim Sistemi";
}
