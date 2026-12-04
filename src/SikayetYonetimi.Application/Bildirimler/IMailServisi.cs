namespace SikayetYonetimi.Application.Bildirimler;

// SMTP ile mail (Ali karari 04.12: sadece hesap maili ve insan eliyle yazilan nihai cozum; yapay zeka surecleri mail atmaz).
// Uygulamasi Infrastructure'da (MailKit). Mail gonderilemezse MailGonderilemediHatasi: islem geri alinmaz,
// loglanir (cozum veritabanina yazildi, vatandas sitede gorur).
public interface IMailServisi
{
    Task NihaiCozumBildirAsync(string eposta, string sikayetBasligi, string cozumMetni, CancellationToken iptal);

    // Hesap mailleri: baglanti web sitesindeki ilgili sayfaya gider (tek kullanimlik kodla).
    Task EpostaDogrulamaGonderAsync(string eposta, string adSoyad, string baglanti, CancellationToken iptal);

    Task SifreBelirlemeGonderAsync(string eposta, string adSoyad, string baglanti, CancellationToken iptal);

    Task SifreSifirlamaGonderAsync(string eposta, string adSoyad, string baglanti, CancellationToken iptal);
}

public sealed class MailGonderilemediHatasi(string mesaj, Exception? ic = null) : Exception(mesaj, ic);
