namespace SikayetYonetimi.Desktop.Core.Ortak;

// Sunucudaki durum degerleri (API metin olarak verir) ve ekranda gorunen Turkce adlari.
public static class SikayetDurumlari
{
    public const string OtoCozumBekliyor = "OtoCozumBekliyor";
    public const string Yonlendirilmemis = "Yonlendirilmemis";
    public const string Departmanda = "Departmanda";
    public const string Cozuldu = "Cozuldu";

    private static readonly Dictionary<string, string> Adlar = new()
    {
        [OtoCozumBekliyor] = "Vatandaşın cevabı bekleniyor",
        [Yonlendirilmemis] = "Yönlendirilmemiş",
        [Departmanda] = "Departmanda",
        [Cozuldu] = "Çözüldü"
    };

    public static string Ad(string durum) => Adlar.GetValueOrDefault(durum, durum);

    public static string OncelikAdi(string oncelik) => oncelik == "Yuksek" ? "Yüksek" : "Normal";

    private static readonly Dictionary<string, string> HareketAdlari = new()
    {
        ["Olusturuldu"] = "Oluşturuldu",
        ["DepartmanaAtandi"] = "Departmana atandı",
        ["Aktarildi"] = "Aktarıldı",
        ["OtoCozumKabulEdildi"] = "Vatandaş otomatik çözümü kabul etti",
        ["OtoCozumReddedildi"] = "Vatandaş otomatik çözümü reddetti",
        ["OtoCozumZamanAsimi"] = "3 gün cevap gelmedi, departmana iletildi",
        ["Cozuldu"] = "Çözüldü"
    };

    public static string HareketAdi(string tur) => HareketAdlari.GetValueOrDefault(tur, tur);
}
