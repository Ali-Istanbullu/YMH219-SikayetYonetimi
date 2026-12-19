namespace SikayetYonetimi.Application.Raporlar;

// API'nin indirtecegi dosya.
public sealed record RaporDosyasi(string DosyaAdi, byte[] Icerik)
{
    public const string IcerikTuru = "application/pdf";
}
