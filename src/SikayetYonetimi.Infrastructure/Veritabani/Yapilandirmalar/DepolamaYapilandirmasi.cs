using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SikayetYonetimi.Infrastructure.Dosyalar;

namespace SikayetYonetimi.Infrastructure.Veritabani.Yapilandirmalar;

internal sealed class EkDosyasiYapilandirmasi : IEntityTypeConfiguration<EkDosyasi>
{
    public void Configure(EntityTypeBuilder<EkDosyasi> d)
    {
        d.ToTable("ek_dosyalari");
        d.HasKey(x => x.Anahtar);
        d.Property(x => x.Anahtar).HasMaxLength(32);
        d.Property(x => x.Icerik).IsRequired();
    }
}

internal sealed class VeriKorumaAnahtariYapilandirmasi : IEntityTypeConfiguration<VeriKorumaAnahtari>
{
    public void Configure(EntityTypeBuilder<VeriKorumaAnahtari> a)
    {
        a.ToTable("veri_koruma_anahtarlari");
        a.HasKey(x => x.Id);
        a.Property(x => x.Ad).HasMaxLength(200);
        a.Property(x => x.Xml).IsRequired();
    }
}
