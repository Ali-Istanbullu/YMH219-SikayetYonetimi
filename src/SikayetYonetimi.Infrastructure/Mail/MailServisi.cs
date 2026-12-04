using System.Net;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using SikayetYonetimi.Application.Bildirimler;

namespace SikayetYonetimi.Infrastructure.Mail;

// MailKit ile SMTP. Her mail ayri baglanti (gunde az sayida mail; baglanti havuzu gereksiz karmasiklik).
// Kullanicidan gelen metinler (baslik, cozum, ad) HTML'e kodlanarak konur: HTML/script enjeksiyonu olmaz.
// Her mailin duz metin surumu de var (HTML gostermeyen istemciler ve spam filtreleri icin).
internal sealed class MailServisi(IOptions<SmtpAyarlari> ayarlar, ILogger<MailServisi> log) : IMailServisi
{
    private readonly SmtpAyarlari _ayarlar = ayarlar.Value;

    public Task NihaiCozumBildirAsync(string eposta, string sikayetBasligi, string cozumMetni, CancellationToken iptal) =>
        GonderAsync(eposta, $"Şikayetiniz çözüldü: {sikayetBasligi}",
            $"Merhaba,\n\n\"{sikayetBasligi}\" başlıklı şikayetiniz çözüldü.\n\nÇözüm:\n{cozumMetni}\n\nŞikayet Yönetim Sistemi",
            $"<p>Merhaba,</p><p><b>{H(sikayetBasligi)}</b> başlıklı şikayetiniz çözüldü.</p><p><b>Çözüm:</b><br>{Satirlar(cozumMetni)}</p>",
            iptal);

    public Task EpostaDogrulamaGonderAsync(string eposta, string adSoyad, string baglanti, CancellationToken iptal) =>
        GonderAsync(eposta, "E-posta adresinizi doğrulayın",
            $"Merhaba {adSoyad},\n\nHesabınızı etkinleştirmek için bu bağlantıyı açın:\n{baglanti}\n\nBu kaydı siz yapmadıysanız bu maili yok sayın.",
            $"<p>Merhaba {H(adSoyad)},</p><p>Hesabınızı etkinleştirmek için <a href=\"{H(baglanti)}\">e-posta adresinizi doğrulayın</a>.</p>" +
            "<p>Bu kaydı siz yapmadıysanız bu maili yok sayın.</p>",
            iptal);

    public Task SifreBelirlemeGonderAsync(string eposta, string adSoyad, string baglanti, CancellationToken iptal) =>
        GonderAsync(eposta, "Çalışan hesabınız açıldı: şifrenizi belirleyin",
            $"Merhaba {adSoyad},\n\nŞikayet Yönetim Sistemi'nde sizin için çalışan hesabı açıldı. Şifrenizi belirlemek için:\n{baglanti}",
            $"<p>Merhaba {H(adSoyad)},</p><p>Şikayet Yönetim Sistemi'nde sizin için çalışan hesabı açıldı.</p>" +
            $"<p><a href=\"{H(baglanti)}\">Şifrenizi belirleyin</a></p>",
            iptal);

    public Task SifreSifirlamaGonderAsync(string eposta, string adSoyad, string baglanti, CancellationToken iptal) =>
        GonderAsync(eposta, "Şifre sıfırlama",
            $"Merhaba {adSoyad},\n\nYeni şifre belirlemek için:\n{baglanti}\n\nBu isteği siz yapmadıysanız bu maili yok sayın; şifreniz değişmez.",
            $"<p>Merhaba {H(adSoyad)},</p><p><a href=\"{H(baglanti)}\">Yeni şifre belirleyin</a></p>" +
            "<p>Bu isteği siz yapmadıysanız bu maili yok sayın; şifreniz değişmez.</p>",
            iptal);

    private async Task GonderAsync(string alici, string konu, string duzMetin, string html, CancellationToken iptal)
    {
        var mesaj = new MimeMessage();
        mesaj.From.Add(new MailboxAddress(_ayarlar.GonderenAd, _ayarlar.GonderenAdres));
        mesaj.To.Add(MailboxAddress.Parse(alici));
        mesaj.Subject = konu;
        mesaj.Body = new BodyBuilder { TextBody = duzMetin, HtmlBody = html }.ToMessageBody();

        try
        {
            using var istemci = new SmtpClient { Timeout = 15_000 };
            await istemci.ConnectAsync(_ayarlar.Sunucu, _ayarlar.Port,
                _ayarlar.Tls ? SecureSocketOptions.StartTls : SecureSocketOptions.None, iptal);
            if (!string.IsNullOrEmpty(_ayarlar.KullaniciAdi))
            {
                await istemci.AuthenticateAsync(_ayarlar.KullaniciAdi, _ayarlar.Sifre ?? "", iptal);
            }
            await istemci.SendAsync(new SendRequest(mesaj), iptal);
            await istemci.DisconnectAsync(quit: true, iptal);
            log.LogInformation("Mail gonderildi: {Konu}", konu);   // alici adresi loglanmaz (KVKK)
        }
        catch (Exception hata) when (hata is not OperationCanceledException)
        {
            throw new MailGonderilemediHatasi($"Mail gönderilemedi ({_ayarlar.Sunucu}:{_ayarlar.Port}).", hata);
        }
    }

    private static string H(string metin) => WebUtility.HtmlEncode(metin);

    private static string Satirlar(string metin) => H(metin).ReplaceLineEndings("<br>");
}
