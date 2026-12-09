namespace SikayetYonetimi.Infrastructure.Mail;

// "Brevo" bolumu (Mail:Saglayici = Brevo iken). API anahtari SIRDIR: appsettings'e yazilmaz
// (Render panelinde Brevo__ApiAnahtari). Gonderen adres Brevo panelinde DOGRULANMIS olmali, yoksa Brevo reddeder.
public sealed class BrevoAyarlari
{
    public const string Bolum = "Brevo";

    public string ApiAnahtari { get; set; } = "";
    public string GonderenAdres { get; set; } = "";
    public string GonderenAd { get; set; } = "Şikayet Yönetim Sistemi";
    public Uri AdresTabani { get; set; } = new("https://api.brevo.com/");
}
