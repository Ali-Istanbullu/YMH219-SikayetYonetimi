using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SikayetYonetimi.Domain.Departmanlar;
using SikayetYonetimi.Domain.Sikayetler;
using SikayetYonetimi.Infrastructure.Kimlik;

namespace SikayetYonetimi.Infrastructure.Veritabani.Yapilandirmalar;

// Sikayet ve ona bagli mesaj, ek, hareket tablolari. Koleksiyonlar Sikayet'in private alanlarindan (_mesajlar ...)
// okunup yazilir: disaridan ekleme yine sadece Sikayet'in metotlariyla olur.
internal sealed class SikayetYapilandirmasi : IEntityTypeConfiguration<Sikayet>
{
    public void Configure(EntityTypeBuilder<Sikayet> s)
    {
        s.ToTable("sikayetler");
        s.HasKey(x => x.Id);
        // Kimlikler uygulamada uretilir (Guid v7). EF'e "veritabani uretir" denirse, mevcut sikayete eklenen yeni mesaj
        // "degismis kayit" sanilir ve INSERT yerine UPDATE denenir; bu yuzden butun varliklarda ValueGeneratedNever.
        s.Property(x => x.Id).ValueGeneratedNever();
        s.Property(x => x.Baslik).HasMaxLength(Sikayet.BaslikEnFazla).IsRequired();
        s.Property(x => x.OrijinalMetin).HasMaxLength(Sikayet.MetinEnFazla).IsRequired();
        s.Property(x => x.Metin).HasMaxLength(Sikayet.MetinEnFazla).IsRequired();
        s.Property(x => x.OtoCozumMetni).HasMaxLength(Sikayet.OtoCozumEnFazla);

        s.HasOne<Kullanici>().WithMany().HasForeignKey(x => x.VatandasId).OnDelete(DeleteBehavior.Restrict);
        s.HasOne<Departman>().WithMany().HasForeignKey(x => x.DepartmanId).OnDelete(DeleteBehavior.Restrict);

        s.HasMany(x => x.Mesajlar).WithOne().HasForeignKey(m => m.SikayetId).OnDelete(DeleteBehavior.Cascade);
        s.HasMany(x => x.Ekler).WithOne().HasForeignKey(e => e.SikayetId).OnDelete(DeleteBehavior.Cascade);
        s.HasMany(x => x.Hareketler).WithOne().HasForeignKey(h => h.SikayetId).OnDelete(DeleteBehavior.Cascade);
        s.Navigation(x => x.Mesajlar).HasField("_mesajlar").UsePropertyAccessMode(PropertyAccessMode.Field);
        s.Navigation(x => x.Ekler).HasField("_ekler").UsePropertyAccessMode(PropertyAccessMode.Field);
        s.Navigation(x => x.Hareketler).HasField("_hareketler").UsePropertyAccessMode(PropertyAccessMode.Field);

        // Sik kullanilan sorgular: vatandasin sikayetleri, departman kuyrugu, arka plan isleri.
        s.HasIndex(x => new { x.VatandasId, x.OlusturmaZamani });
        s.HasIndex(x => new { x.DepartmanId, x.Durum, x.OlusturmaZamani });
        s.HasIndex(x => new { x.Durum, x.OlusturmaZamani });
        s.HasIndex(x => new { x.Durum, x.CozumZamani });
    }
}

internal sealed class MesajYapilandirmasi : IEntityTypeConfiguration<Mesaj>
{
    public void Configure(EntityTypeBuilder<Mesaj> m)
    {
        m.ToTable("mesajlar");
        m.HasKey(x => x.Id);
        m.Property(x => x.Id).ValueGeneratedNever();
        m.Property(x => x.Metin).HasMaxLength(Mesaj.MetinEnFazla).IsRequired();
        m.HasIndex(x => new { x.SikayetId, x.Zaman });
    }
}

internal sealed class EkYapilandirmasi : IEntityTypeConfiguration<Ek>
{
    public void Configure(EntityTypeBuilder<Ek> e)
    {
        e.ToTable("ekler");
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).ValueGeneratedNever();
        e.Property(x => x.DosyaAdi).HasMaxLength(Ek.DosyaAdiEnFazla).IsRequired();
        e.Property(x => x.IcerikTuru).HasMaxLength(100).IsRequired();
        e.Property(x => x.DepoAnahtari).HasMaxLength(200).IsRequired();
    }
}

internal sealed class SikayetHareketiYapilandirmasi : IEntityTypeConfiguration<SikayetHareketi>
{
    public void Configure(EntityTypeBuilder<SikayetHareketi> h)
    {
        h.ToTable("sikayet_hareketleri");
        h.HasKey(x => x.Id);
        h.Property(x => x.Id).ValueGeneratedNever();
        h.Property(x => x.Aciklama).HasMaxLength(SikayetHareketi.AciklamaEnFazla);
        h.HasIndex(x => new { x.SikayetId, x.Zaman });
    }
}
