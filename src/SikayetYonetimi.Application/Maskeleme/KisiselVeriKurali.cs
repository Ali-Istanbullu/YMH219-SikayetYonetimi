using System.Text.RegularExpressions;

namespace SikayetYonetimi.Application.Maskeleme;

// Bir kisisel veri turunu taniyan kural (cok bicimlilik: her tur kendi aday kalibini ve dogrulamasini verir).
// Ornek: TC kimlik no sadece 11 hane degil, resmi kontrol hanelerini de saglamali; yoksa siparis numarasi gibi
// rastgele 11 haneli sayilar gereksiz yere maskelenir.
public abstract class KisiselVeriKurali
{
    protected abstract Regex Aday { get; }

    // Yer tutucudaki tur adi: [TELEFON_1], [TC_2] ...
    public abstract string Tur { get; }

    // Adayin gercekten bu veri turu olup olmadigi (varsayilan: kalip yeterli).
    protected virtual bool Gecerli(string aday) => true;

    // Gecerli her eslesmeyi yerTutucuUret'in verdigi metinle degistirir.
    public string Maskele(string metin, Func<string, string> yerTutucuUret) =>
        Aday.Replace(metin, eslesme => Gecerli(eslesme.Value) ? yerTutucuUret(eslesme.Value) : eslesme.Value);

    protected static string SadeceRakam(string metin) => new([.. metin.Where(char.IsAsciiDigit)]);
}
