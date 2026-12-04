using System.Numerics;
using System.Text.RegularExpressions;

namespace SikayetYonetimi.Application.Maskeleme;

// IBAN: "TR" + 24 hane (aralarda bosluk olabilir), ISO 13616 mod-97 kontrolu (sonuc 1 olmali).
public sealed partial class IbanKurali : KisiselVeriKurali
{
    [GeneratedRegex(@"\bTR\d{2}(?:\s?\d{4}){5}\s?\d{2}\b", RegexOptions.IgnoreCase)]
    private static partial Regex AdayKalip();

    protected override Regex Aday => AdayKalip();

    public override string Tur => "IBAN";

    protected override bool Gecerli(string aday)
    {
        string iban = new([.. aday.Where(c => !char.IsWhiteSpace(c))]);
        iban = iban.ToUpperInvariant();
        // Ilk 4 karakter sona alinir, harfler sayiya cevrilir (T=29, R=27), mod 97 == 1.
        string yeniden = iban[4..] + iban[..4];
        string sayisal = string.Concat(yeniden.Select(c => char.IsAsciiLetter(c) ? (c - 'A' + 10).ToString() : c.ToString()));
        return BigInteger.Parse(sayisal) % 97 == 1;
    }
}
