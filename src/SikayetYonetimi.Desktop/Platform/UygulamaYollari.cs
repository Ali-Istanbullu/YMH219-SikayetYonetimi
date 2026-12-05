namespace SikayetYonetimi.Desktop.Platform;

// Masaustu uygulamasinin dosyalari (program klasorune veri yazilmaz):
//   %LocalAppData%\SikayetYonetimi\ayarlar.json   son sunucu adresi ve e-posta (sir degil)
//   %LocalAppData%\SikayetYonetimi\oturum.dat     "Beni hatirla" yenileme anahtari (DPAPI ile sifreli)
//   %LocalAppData%\SikayetYonetimi\logs\          log (1 MB x 5)
// Klasorler silinirse ilk kullanimda yeniden olusturulur.
public static class UygulamaYollari
{
    public static string KokKlasor()
    {
        string klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SikayetYonetimi");
        Directory.CreateDirectory(klasor);
        return klasor;
    }

    public static string AyarDosyasi() => Path.Combine(KokKlasor(), "ayarlar.json");

    public static string OturumDosyasi() => Path.Combine(KokKlasor(), "oturum.dat");

    public static string GunlukDosyasi()
    {
        string klasor = Path.Combine(KokKlasor(), "logs");
        Directory.CreateDirectory(klasor);
        return Path.Combine(klasor, "sikayetyonetimi.log");
    }
}
