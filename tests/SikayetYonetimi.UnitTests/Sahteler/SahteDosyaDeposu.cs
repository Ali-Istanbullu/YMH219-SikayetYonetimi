using SikayetYonetimi.Application.Dosyalar;

namespace SikayetYonetimi.UnitTests.Sahteler;

public sealed class SahteDosyaDeposu : IDosyaDeposu
{
    public Dictionary<string, byte[]> Dosyalar { get; } = [];

    public async Task<string> KaydetAsync(Stream icerik, CancellationToken iptal)
    {
        using var bellek = new MemoryStream();
        await icerik.CopyToAsync(bellek, iptal);
        string anahtar = Guid.NewGuid().ToString("N");
        Dosyalar[anahtar] = bellek.ToArray();
        return anahtar;
    }

    public Task<Stream> AcAsync(string anahtar, CancellationToken iptal) =>
        Task.FromResult<Stream>(new MemoryStream(Dosyalar[anahtar]));

    public Task SilAsync(string anahtar, CancellationToken iptal)
    {
        Dosyalar.Remove(anahtar);
        return Task.CompletedTask;
    }
}
