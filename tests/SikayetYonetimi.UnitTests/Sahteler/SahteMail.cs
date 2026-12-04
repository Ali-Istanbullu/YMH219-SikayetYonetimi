using SikayetYonetimi.Application.Bildirimler;

namespace SikayetYonetimi.UnitTests.Sahteler;

public sealed class SahteMail : IMailServisi
{
    public List<(string Eposta, string Baslik, string Metin)> Gonderilenler { get; } = [];
    public bool Bozuk { get; set; }

    public Task NihaiCozumBildirAsync(string eposta, string sikayetBasligi, string cozumMetni, CancellationToken iptal)
    {
        if (Bozuk)
        {
            throw new MailGonderilemediHatasi("SMTP yok");
        }
        Gonderilenler.Add((eposta, sikayetBasligi, cozumMetni));
        return Task.CompletedTask;
    }

    public Task EpostaDogrulamaGonderAsync(string eposta, string adSoyad, string baglanti, CancellationToken iptal) =>
        Hesap(eposta, "dogrulama", baglanti);

    public Task SifreBelirlemeGonderAsync(string eposta, string adSoyad, string baglanti, CancellationToken iptal) =>
        Hesap(eposta, "sifre-belirleme", baglanti);

    public Task SifreSifirlamaGonderAsync(string eposta, string adSoyad, string baglanti, CancellationToken iptal) =>
        Hesap(eposta, "sifre-sifirlama", baglanti);

    private Task Hesap(string eposta, string tur, string baglanti)
    {
        if (Bozuk)
        {
            throw new MailGonderilemediHatasi("SMTP yok");
        }
        Gonderilenler.Add((eposta, tur, baglanti));
        return Task.CompletedTask;
    }
}
