using System.Text.RegularExpressions;

namespace SikayetYonetimi.Application.Maskeleme;

// Turkiye cep/sabit telefon: +90 / 0090 / 0 ile ya da onsuz, 10 hane (ilk hane 2-5), aralarda bosluk, tire, nokta,
// parantez olabilir. Ornek: 0532 123 45 67, +90 (212) 555-1234, 5321234567.
public sealed partial class TelefonKurali : KisiselVeriKurali
{
    [GeneratedRegex(@"(?<![\d+])(?:(?:\+|00)90[\s.\-]?|0)?\(?[2-5]\d{2}\)?[\s.\-]?\d{3}[\s.\-]?\d{2}[\s.\-]?\d{2}(?!\d)")]
    private static partial Regex AdayKalip();

    protected override Regex Aday => AdayKalip();

    public override string Tur => "TELEFON";

    protected override bool Gecerli(string aday)
    {
        string rakamlar = SadeceRakam(aday);
        if (rakamlar.StartsWith("0090") && rakamlar.Length == 14)
        {
            rakamlar = rakamlar[4..];
        }
        else if (rakamlar.StartsWith("90") && rakamlar.Length == 12)
        {
            rakamlar = rakamlar[2..];
        }
        else if (rakamlar.StartsWith('0') && rakamlar.Length == 11)
        {
            rakamlar = rakamlar[1..];
        }
        return rakamlar.Length == 10;
    }
}
