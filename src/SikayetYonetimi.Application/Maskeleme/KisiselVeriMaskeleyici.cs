namespace SikayetYonetimi.Application.Maskeleme;

// Metin yapay zekaya gitmeden once kisisel verileri numarali yer tutuculara cevirir (Ali karari 04.12, KVKK):
// "beni 0532 123 45 67'den arayin" -> "beni [TELEFON_1]'den arayin". Yapay zekanin dondurdugu metinde yer tutucular
// GeriAc ile asil degerlerine cevrilir; boylece vatandasin onayladigi metinde telefonu kaybolmaz ama yapay zeka
// saglayicisi onu hic gormez.
// Sira onemli: once IBAN ve e-posta (icindeki rakamlar telefon/TC sanilmasin), sonra TC, en son telefon.
public sealed class KisiselVeriMaskeleyici(IEnumerable<KisiselVeriKurali> kurallar)
{
    private readonly IReadOnlyList<KisiselVeriKurali> _kurallar = [.. kurallar];

    public static KisiselVeriMaskeleyici Varsayilan() =>
        new([new IbanKurali(), new EpostaKurali(), new TcKimlikKurali(), new TelefonKurali()]);

    public MaskeliMetin Maskele(string metin)
    {
        var degerler = new Dictionary<string, string>();
        string sonuc = metin;
        foreach (KisiselVeriKurali kural in _kurallar)
        {
            int sayac = 0;
            sonuc = kural.Maskele(sonuc, deger =>
            {
                string yerTutucu = $"[{kural.Tur}_{++sayac}]";
                degerler[yerTutucu] = deger;
                return yerTutucu;
            });
        }
        return new MaskeliMetin(sonuc, degerler);
    }
}

// Maskelenmis metin ve yer tutucu -> asil deger tablosu (sadece sunucu belleginde, yapay zekaya gitmez).
public sealed record MaskeliMetin(string Metin, IReadOnlyDictionary<string, string> Degerler)
{
    public bool MaskelemeVar => Degerler.Count > 0;

    public string GeriAc(string yapayZekaMetni) =>
        Degerler.Aggregate(yapayZekaMetni, (m, kv) => m.Replace(kv.Key, kv.Value, StringComparison.Ordinal));
}
