namespace SikayetYonetimi.Application.Dosyalar;

// Ek dosyalarin sunucu diskinde saklanmasi (Ali karari: dosyalar API ile ayni sunucuda). Dosya rastgele bir anahtarla
// kaydedilir, kullanicinin verdigi ad dosya sistemine hic girmez (yol saldirisi olmasin).
public interface IDosyaDeposu
{
    Task<string> KaydetAsync(Stream icerik, CancellationToken iptal);

    Task<Stream> AcAsync(string anahtar, CancellationToken iptal);

    Task SilAsync(string anahtar, CancellationToken iptal);
}
