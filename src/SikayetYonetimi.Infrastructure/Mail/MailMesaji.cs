namespace SikayetYonetimi.Infrastructure.Mail;

// Gonderilecek tek mail: icerigi MailServisi hazirlar, gonderici sadece tasir.
// Html'deki kullanici metinleri zaten HTML'e kodlanmistir.
internal sealed record MailMesaji(string Alici, string Konu, string DuzMetin, string Html);
