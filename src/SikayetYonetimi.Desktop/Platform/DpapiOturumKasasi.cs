using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SikayetYonetimi.Desktop.Core.Gunluk;
using SikayetYonetimi.Desktop.Core.Oturum;

namespace SikayetYonetimi.Desktop.Platform;

// "Beni hatirla" anahtari diskte Windows DPAPI ile sifreli (CurrentUser): sadece bu Windows kullanicisi, bu bilgisayarda
// acabilir; dosya baska yere kopyalansa da okunamaz. Ek entropi: dosya baska bir DPAPI kullanan uygulamayla karismasin.
// Dosya bozuk/okunamaz ise kayit yok sayilir (kullanici yeniden giris yapar).
public sealed class DpapiOturumKasasi(string dosyaYolu, IGunlukcu gunluk) : IOturumKasasi
{
    private static readonly byte[] Entropi = "SikayetYonetimi.Oturum.v1"u8.ToArray();

    public KayitliOturum? Oku()
    {
        try
        {
            if (!File.Exists(dosyaYolu)) return null;
            byte[] acik = ProtectedData.Unprotect(File.ReadAllBytes(dosyaYolu), Entropi, DataProtectionScope.CurrentUser);
            return JsonSerializer.Deserialize<KayitliOturum>(acik);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException or CryptographicException or JsonException)
        {
            gunluk.Uyari($"Kayitli oturum okunamadi, yok sayiliyor: {hata.GetType().Name}");
            Sil();
            return null;
        }
    }

    public void Kaydet(KayitliOturum oturum)
    {
        try
        {
            byte[] sifreli = ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(oturum), Entropi, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(dosyaYolu, sifreli);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException or CryptographicException)
        {
            gunluk.Uyari($"Oturum hatirlanamadi (dosya yazilamadi): {hata.GetType().Name}");
        }
    }

    public void Sil()
    {
        try
        {
            File.Delete(dosyaYolu);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            gunluk.Uyari($"Kayitli oturum silinemedi: {hata.GetType().Name}");
        }
    }
}
