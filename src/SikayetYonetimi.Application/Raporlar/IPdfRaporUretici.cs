namespace SikayetYonetimi.Application.Raporlar;

// Rapor verisini PDF'e cevirir (uygulamasi Infrastructure'da, QuestPDF). Testlerde sahte.
public interface IPdfRaporUretici
{
    byte[] IstatistikRaporu(IstatistikRaporuVerisi veri);
}
