using Microsoft.EntityFrameworkCore;
using SikayetYonetimi.Application.Dosyalar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Infrastructure.Veritabani;

namespace SikayetYonetimi.Infrastructure.Dosyalar;

// Ekler PostgreSQL'de (bytea). Sebep (Ali karari 05.12): sunucu Render ucretsiz katmani; diski kalici degil (yeniden
// baslayinca/uyuyunca silinir). Ek en fazla 5 MB x 3, cozulen sikayetle 90 gun sonra silinir.
// KaydetAsync kaydi sadece ekler; diske/veritabanina yazma IIslemBirimi.KaydetAsync ile Ek kaydiyla AYNI islemde olur.
internal sealed class VeritabaniDosyaDeposu(UygulamaVeritabani vt, ISaat saat) : IDosyaDeposu
{
    public async Task<string> KaydetAsync(Stream icerik, CancellationToken iptal)
    {
        using var bellek = new MemoryStream();
        await icerik.CopyToAsync(bellek, iptal);
        string anahtar = Guid.NewGuid().ToString("N");
        vt.EkDosyalari.Add(new EkDosyasi { Anahtar = anahtar, Icerik = bellek.ToArray(), OlusturmaZamani = saat.Simdi });
        return anahtar;
    }

    public async Task<Stream> AcAsync(string anahtar, CancellationToken iptal)
    {
        byte[] icerik = await vt.EkDosyalari.AsNoTracking().Where(d => d.Anahtar == anahtar).Select(d => d.Icerik).FirstOrDefaultAsync(iptal)
            ?? throw new FileNotFoundException("Ek dosyası veritabanında yok.", anahtar);
        return new MemoryStream(icerik, writable: false);
    }

    // Kaydedilmemis (izlenen) kayit varsa birakilir: islem birimi kaydetmeden kapanirsa zaten yazilmaz.
    public Task SilAsync(string anahtar, CancellationToken iptal) =>
        vt.EkDosyalari.Where(d => d.Anahtar == anahtar).ExecuteDeleteAsync(iptal);
}
