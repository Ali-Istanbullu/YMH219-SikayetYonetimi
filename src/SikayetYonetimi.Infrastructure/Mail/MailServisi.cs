using System.Net;
using SikayetYonetimi.Application.Bildirimler;

namespace SikayetYonetimi.Infrastructure.Mail;

// Maillerin ICERIGI (konu, duz metin, HTML). Gonderme isi IMailGonderici'de (SMTP ya da Brevo).
// Kullanicidan gelen metinler (baslik, cozum, ad) HTML'e kodlanarak konur: HTML/script enjeksiyonu olmaz.
internal sealed class MailServisi(IMailGonderici gonderici) : IMailServisi
{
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

    private Task GonderAsync(string alici, string konu, string duzMetin, string html, CancellationToken iptal) =>
        gonderici.GonderAsync(new MailMesaji(alici, konu, duzMetin, html), iptal);

    private static string H(string metin) => WebUtility.HtmlEncode(metin);

    private static string Satirlar(string metin) => H(metin).ReplaceLineEndings("<br>");
}
