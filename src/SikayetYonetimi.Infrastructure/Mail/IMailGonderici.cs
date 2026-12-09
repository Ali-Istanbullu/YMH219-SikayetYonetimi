namespace SikayetYonetimi.Infrastructure.Mail;

// Maili goturen yol: SMTP (gelistirmede Mailpit, SMTP'ye izin veren sunucularda) ya da Brevo HTTP API
// (Render ucretsiz SMTP portlarini engelliyor; Ali karari 09.12). Secim "Mail:Saglayici" ayarindan.
// Gonderemezse SADECE MailGonderilemediHatasi firlatir; iptal OperationCanceledException olarak kalir.
internal interface IMailGonderici
{
    Task GonderAsync(MailMesaji mesaj, CancellationToken iptal);
}
