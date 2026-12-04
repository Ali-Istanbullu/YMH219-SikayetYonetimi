namespace SikayetYonetimi.Domain.Ortak;

// Varliklarin ortak giris kontrolleri. Ihlalde DomainHatasi (kullaniciya gosterilecek mesajla).
internal static class Kontrol
{
    // Bos olmayan, en fazla enFazla karakterlik metin; bastaki/sondaki bosluklar kirpilir.
    public static string Metin(string? deger, string alanAdi, int enFazla)
    {
        string kirpilmis = deger?.Trim() ?? "";
        if (kirpilmis.Length == 0)
        {
            throw new DomainHatasi($"{alanAdi} boş olamaz.");
        }
        if (kirpilmis.Length > enFazla)
        {
            throw new DomainHatasi($"{alanAdi} en fazla {enFazla} karakter olabilir ({kirpilmis.Length} karakter girildi).");
        }
        return kirpilmis;
    }

    public static Guid Kimlik(Guid deger, string alanAdi) =>
        deger == Guid.Empty ? throw new DomainHatasi($"{alanAdi} belirtilmedi.") : deger;
}
