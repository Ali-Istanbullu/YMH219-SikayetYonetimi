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
}
