namespace SikayetYonetimi.Application.Dosyalar;

// Dosyanin gercek turu, tarayicinin soyledigi Content-Type'a degil ilk baytlarina (imzasina) bakilarak bulunur:
// "foto.jpg" adli bir .exe yuklenemesin. Desteklenenler: JPEG, PNG, WebP, PDF.
public static class DosyaImzasi
{
    public const int GerekenBayt = 12;

    public static string? IcerikTurunuBul(ReadOnlySpan<byte> bas)
    {
        if (bas.Length >= 3 && bas[0] == 0xFF && bas[1] == 0xD8 && bas[2] == 0xFF)
        {
            return "image/jpeg";
        }
        if (bas.Length >= 8 && bas[..8].SequenceEqual((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return "image/png";
        }
        if (bas.Length >= 12 && bas[..4].SequenceEqual("RIFF"u8) && bas[8..12].SequenceEqual("WEBP"u8))
        {
            return "image/webp";
        }
        if (bas.Length >= 5 && bas[..5].SequenceEqual("%PDF-"u8))
        {
            return "application/pdf";
        }
        return null;
    }
}
