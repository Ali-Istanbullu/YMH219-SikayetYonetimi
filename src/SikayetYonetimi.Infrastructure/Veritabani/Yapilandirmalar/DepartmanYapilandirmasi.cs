using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SikayetYonetimi.Domain.Departmanlar;

namespace SikayetYonetimi.Infrastructure.Veritabani.Yapilandirmalar;

internal sealed class DepartmanYapilandirmasi : IEntityTypeConfiguration<Departman>
{
    public void Configure(EntityTypeBuilder<Departman> d)
    {
        d.ToTable("departmanlar");
        d.HasKey(x => x.Id);
        d.Property(x => x.Id).ValueGeneratedNever();
        d.Property(x => x.Ad).HasMaxLength(Departman.AdEnFazla).IsRequired();
        // Ayni ad iki kez olmasin (buyuk/kucuk harf duyarsiz kontrol uygulamada; burada tam esitlik son guvence).
        d.HasIndex(x => x.Ad).IsUnique();
    }
}
