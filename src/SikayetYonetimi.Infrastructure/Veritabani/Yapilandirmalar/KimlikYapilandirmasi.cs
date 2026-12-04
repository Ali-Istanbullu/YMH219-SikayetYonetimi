using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SikayetYonetimi.Domain.Departmanlar;
using SikayetYonetimi.Infrastructure.Kimlik;

namespace SikayetYonetimi.Infrastructure.Veritabani.Yapilandirmalar;

internal sealed class KullaniciYapilandirmasi : IEntityTypeConfiguration<Kullanici>
{
    public void Configure(EntityTypeBuilder<Kullanici> k)
    {
        k.Property(x => x.AdSoyad).HasMaxLength(100).IsRequired();
        k.HasOne<Departman>().WithMany().HasForeignKey(x => x.DepartmanId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class YenilemeAnahtariYapilandirmasi : IEntityTypeConfiguration<YenilemeAnahtari>
{
    public void Configure(EntityTypeBuilder<YenilemeAnahtari> y)
    {
        y.ToTable("yenileme_anahtarlari");
        y.HasKey(x => x.Id);
        y.Property(x => x.Ozet).HasMaxLength(64).IsRequired();
        y.HasIndex(x => x.Ozet).IsUnique();
        y.HasIndex(x => x.KullaniciId);
        y.HasIndex(x => x.SonKullanma);
        y.HasOne<Kullanici>().WithMany().HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Cascade);
    }
}
