using Microsoft.Extensions.Options;
using SikayetYonetimi.Application.Dosyalar;

namespace SikayetYonetimi.Infrastructure.Dosyalar;

// Ekleri diskte saklar. Dosya adi kullanicidan ALINMAZ: anahtar sunucunun urettigi GUID (32 hex). Disaridan gelen
// anahtar once bu bicime gore kontrol edilir; "..\..\" gibi yol gezintisi mumkun degil.
// Yazma once gecici dosyaya, bitince yeniden adlandirma: yarim kalan yukleme yarim dosya birakmaz.
internal sealed class YerelDosyaDeposu : IDosyaDeposu
{
    private readonly string _kok;

    public YerelDosyaDeposu(IOptions<DosyaAyarlari> ayarlar)
    {
        _kok = Path.GetFullPath(ayarlar.Value.Klasor, AppContext.BaseDirectory);
        Directory.CreateDirectory(_kok);
    }

    public async Task<string> KaydetAsync(Stream icerik, CancellationToken iptal)
    {
        string anahtar = Guid.NewGuid().ToString("N");
        string hedef = Yol(anahtar);
        string gecici = hedef + ".yukleniyor";
        try
        {
            await using (var dosya = new FileStream(gecici, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                await icerik.CopyToAsync(dosya, iptal);
            }
            File.Move(gecici, hedef);
            return anahtar;
        }
        catch
        {
            File.Delete(gecici);
            throw;
        }
    }

    public Task<Stream> AcAsync(string anahtar, CancellationToken iptal)
    {
        string yol = Yol(anahtar);
        if (!File.Exists(yol))
        {
            throw new FileNotFoundException("Ek dosyası diskte yok.", anahtar);
        }
        return Task.FromResult<Stream>(new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true));
    }

    public Task SilAsync(string anahtar, CancellationToken iptal)
    {
        File.Delete(Yol(anahtar));   // dosya yoksa hata vermez
        return Task.CompletedTask;
    }

    private string Yol(string anahtar)
    {
        if (anahtar.Length != 32 || !anahtar.All(char.IsAsciiHexDigitLower))
        {
            throw new ArgumentException("Geçersiz dosya anahtarı.", nameof(anahtar));
        }
        return Path.Combine(_kok, anahtar);
    }
}
