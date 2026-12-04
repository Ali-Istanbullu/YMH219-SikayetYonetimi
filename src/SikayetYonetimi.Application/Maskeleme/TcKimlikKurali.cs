using System.Text.RegularExpressions;

namespace SikayetYonetimi.Application.Maskeleme;

// TC kimlik no: 11 hane, ilk hane 0 degil; 10. hane = ((tek sira toplami * 7) - cift sira toplami) mod 10,
// 11. hane = ilk 10 hanenin toplami mod 10 (Nufus ve Vatandaslik Isleri algoritmasi).
public sealed partial class TcKimlikKurali : KisiselVeriKurali
{
    [GeneratedRegex(@"(?<!\d)[1-9]\d{10}(?!\d)")]
    private static partial Regex AdayKalip();

    protected override Regex Aday => AdayKalip();

    public override string Tur => "TC";

    protected override bool Gecerli(string aday)
    {
        int[] h = [.. aday.Select(c => c - '0')];
        int tek = h[0] + h[2] + h[4] + h[6] + h[8];
        int cift = h[1] + h[3] + h[5] + h[7];
        int onuncu = ((tek * 7 - cift) % 10 + 10) % 10;
        int onbirinci = h.Take(10).Sum() % 10;
        return h[9] == onuncu && h[10] == onbirinci;
    }
}
