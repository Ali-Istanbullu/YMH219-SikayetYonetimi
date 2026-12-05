using System.Text.Json;
using SikayetYonetimi.Desktop.Core.Gunluk;

namespace SikayetYonetimi.Desktop.Core.Oturum;

// Sir olmayan kullanici ayarlari (son sunucu adresi ve e-posta): giris ekrani bir dahaki sefere dolu gelsin.
// Duz JSON dosyasi. Okunamazsa (yok/bozuk) bos ayarla devam edilir; yazilamazsa loglanir, uygulama durmaz.
public sealed class AyarDeposu(string dosyaYolu, IGunlukcu gunluk)
{
    public sealed record Ayarlar(string? SunucuAdresi, string? Eposta);

    public Ayarlar Oku()
    {
        try
        {
            return File.Exists(dosyaYolu)
                ? JsonSerializer.Deserialize<Ayarlar>(File.ReadAllText(dosyaYolu)) ?? new Ayarlar(null, null)
                : new Ayarlar(null, null);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException or JsonException)
        {
            gunluk.Uyari($"Ayar dosyasi okunamadi, varsayilanlar kullaniliyor: {hata.Message}");
            return new Ayarlar(null, null);
        }
    }

    public void Kaydet(Ayarlar ayarlar)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dosyaYolu)!);
            File.WriteAllText(dosyaYolu, JsonSerializer.Serialize(ayarlar));
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            gunluk.Uyari($"Ayar dosyasi yazilamadi: {hata.Message}");
        }
    }
}
