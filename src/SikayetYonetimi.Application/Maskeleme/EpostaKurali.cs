using System.Text.RegularExpressions;

namespace SikayetYonetimi.Application.Maskeleme;

public sealed partial class EpostaKurali : KisiselVeriKurali
{
    [GeneratedRegex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}")]
    private static partial Regex AdayKalip();

    protected override Regex Aday => AdayKalip();

    public override string Tur => "EPOSTA";
}
