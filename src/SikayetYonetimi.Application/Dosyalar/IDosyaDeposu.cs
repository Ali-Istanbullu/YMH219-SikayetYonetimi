namespace SikayetYonetimi.Application.Dosyalar;

// Ek dosyalarinin saklanmasi (uygulamasi Infrastructure'da: veritabani, Ali karari 05.12). Dosya rastgele bir anahtarla
// kaydedilir, kullanicinin verdigi ad depoya hic girmez.
public interface IDosyaDeposu
{
    Task<string> KaydetAsync(Stream icerik, CancellationToken iptal);

    Task<Stream> AcAsync(string anahtar, CancellationToken iptal);

    Task SilAsync(string anahtar, CancellationToken iptal);
}
