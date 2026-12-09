using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using SikayetYonetimi.Application.Bildirimler;

namespace SikayetYonetimi.Infrastructure.Mail;

// MailKit ile SMTP. Her mail ayri baglanti (gunde az sayida mail; baglanti havuzu gereksiz karmasiklik).
// Her mailin duz metin surumu de var (HTML gostermeyen istemciler ve spam filtreleri icin).
internal sealed class SmtpMailGonderici(IOptions<SmtpAyarlari> ayarlar, ILogger<SmtpMailGonderici> log) : IMailGonderici
{
    private readonly SmtpAyarlari _ayarlar = ayarlar.Value;

    public async Task GonderAsync(MailMesaji mesaj, CancellationToken iptal)
    {
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(_ayarlar.GonderenAd, _ayarlar.GonderenAdres));
        mime.To.Add(MailboxAddress.Parse(mesaj.Alici));
        mime.Subject = mesaj.Konu;
        mime.Body = new BodyBuilder { TextBody = mesaj.DuzMetin, HtmlBody = mesaj.Html }.ToMessageBody();

        try
        {
            using var istemci = new SmtpClient { Timeout = 15_000 };
            await istemci.ConnectAsync(_ayarlar.Sunucu, _ayarlar.Port,
                _ayarlar.Tls ? SecureSocketOptions.StartTls : SecureSocketOptions.None, iptal);
            if (!string.IsNullOrEmpty(_ayarlar.KullaniciAdi))
            {
                await istemci.AuthenticateAsync(_ayarlar.KullaniciAdi, _ayarlar.Sifre ?? "", iptal);
            }
            await istemci.SendAsync(new SendRequest(mime), iptal);
            await istemci.DisconnectAsync(quit: true, iptal);
            log.LogInformation("Mail gonderildi (SMTP): {Konu}", mesaj.Konu);   // alici adresi loglanmaz (KVKK)
        }
        catch (Exception hata) when (hata is not OperationCanceledException)
        {
            throw new MailGonderilemediHatasi($"Mail gönderilemedi ({_ayarlar.Sunucu}:{_ayarlar.Port}).", hata);
        }
    }
}
