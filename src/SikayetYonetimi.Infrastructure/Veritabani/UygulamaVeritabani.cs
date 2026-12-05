using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SikayetYonetimi.Domain.Departmanlar;
using SikayetYonetimi.Domain.Sikayetler;
using SikayetYonetimi.Domain.YapayZeka;
using SikayetYonetimi.Infrastructure.Dosyalar;
using SikayetYonetimi.Infrastructure.Kimlik;

namespace SikayetYonetimi.Infrastructure.Veritabani;

// PostgreSQL veritabani (EF Core). Identity tablolari + bizim tablolarimiz. Tablo yapisi Yapilandirmalar/ altindaki
// sinif basina bir IEntityTypeConfiguration ile (varliklar veritabanini bilmez).
// PostgreSQL'in varsayilan WAL (Write-Ahead Logging) ayari degistirilmez (Ali'nin gereksinimi: veri guvenligi).
public sealed class UygulamaVeritabani(DbContextOptions<UygulamaVeritabani> secenekler)
    : IdentityDbContext<Kullanici, IdentityRole<Guid>, Guid>(secenekler)
{
    public DbSet<Sikayet> Sikayetler => Set<Sikayet>();
    public DbSet<Departman> Departmanlar => Set<Departman>();
    public DbSet<YapayZekaKullanimi> YapayZekaKullanimlari => Set<YapayZekaKullanimi>();
    public DbSet<YenilemeAnahtari> YenilemeAnahtarlari => Set<YenilemeAnahtari>();
    public DbSet<EkDosyasi> EkDosyalari => Set<EkDosyasi>();
    public DbSet<VeriKorumaAnahtari> VeriKorumaAnahtarlari => Set<VeriKorumaAnahtari>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.ApplyConfigurationsFromAssembly(typeof(UygulamaVeritabani).Assembly);
    }

    // Enum'lar veritabaninda sayi degil metin: kayitlar okunabilir, enum sirasi degisse bile veri bozulmaz.
    protected override void ConfigureConventions(ModelConfigurationBuilder ayar)
    {
        ayar.Properties<SikayetDurumu>().HaveConversion<string>().HaveMaxLength(30);
        ayar.Properties<Oncelik>().HaveConversion<string>().HaveMaxLength(20);
        ayar.Properties<Duygu>().HaveConversion<string>().HaveMaxLength(20);
        ayar.Properties<CozumSekli>().HaveConversion<string>().HaveMaxLength(20);
        ayar.Properties<HareketTuru>().HaveConversion<string>().HaveMaxLength(40);
    }
}
