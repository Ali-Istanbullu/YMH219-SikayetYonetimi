using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SikayetYonetimi.Domain.Sikayetler;
using SikayetYonetimi.Domain.YapayZeka;
using SikayetYonetimi.Infrastructure.Kimlik;

namespace SikayetYonetimi.Infrastructure.Veritabani.Yapilandirmalar;

internal sealed class YapayZekaKullanimiYapilandirmasi : IEntityTypeConfiguration<YapayZekaKullanimi>
{
    public void Configure(EntityTypeBuilder<YapayZekaKullanimi> k)
    {
        k.ToTable("yapay_zeka_kullanimlari");
        k.HasKey(x => x.Id);
        k.Property(x => x.Id).ValueGeneratedNever();
        k.Property(x => x.OrijinalMetin).HasMaxLength(Sikayet.MetinEnFazla).IsRequired();
        k.Property(x => x.DuzeltilmisMetin).HasMaxLength(Sikayet.MetinEnFazla).IsRequired();
        k.Property(x => x.OtoCozum).HasMaxLength(Sikayet.OtoCozumEnFazla);
        k.Ignore(x => x.Sonuc);
        k.HasOne<Kullanici>().WithMany().HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Cascade);
        k.HasIndex(x => new { x.KullaniciId, x.Zaman });   // kayan 24 saatlik kota
        k.HasIndex(x => x.Zaman);                          // eski analiz temizligi
    }
}
