using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SikayetYonetimi.Infrastructure.Veritabani;

// Sadece "dotnet ef migrations add" icin: migration uretmek veritabanina baglanmaz, baglanti metni yer tutucu.
// Calisan uygulama bu sinifi kullanmaz (DbContext API'de AltyapiKatmaniniEkle ile kurulur).
internal sealed class TasarimZamaniFabrikasi : IDesignTimeDbContextFactory<UygulamaVeritabani>
{
    public UygulamaVeritabani CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<UygulamaVeritabani>()
            .UseNpgsql("Host=localhost;Database=sikayet_tasarim")
            .Options);
}
