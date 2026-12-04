using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SikayetYonetimi.Domain.Departmanlar;
using SikayetYonetimi.Infrastructure.Kimlik;
using SikayetYonetimi.Infrastructure.Veritabani;

namespace SikayetYonetimi.Infrastructure.Tohumlama;

// Uygulama acilirken: bekleyen migration'lari uygular; rolleri, hic departman yoksa ornek departmanlari ve
// (ayarlanmissa) kurucu admini olusturur. Hepsi tekrar calistirilabilir: var olan bir sey yeniden olusturulmaz.
public static class VeritabaniHazirlayici
{
    // Ali karari 04.12 ("Genel sirket seti"). Sadece veritabaninda hic departman yokken eklenir; sonra admin panelden
    // degistirilir / pasiflestirilir.
    public static readonly string[] OrnekDepartmanlar =
        ["Müşteri Hizmetleri", "Faturalandırma", "Teknik Destek", "Kargo ve Teslimat", "İade ve Değişim"];

    public static async Task HazirlaAsync(IServiceProvider kok, CancellationToken iptal = default)
    {
        await using AsyncServiceScope kapsam = kok.CreateAsyncScope();
        IServiceProvider s = kapsam.ServiceProvider;
        ILogger log = s.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(VeritabaniHazirlayici));

        var vt = s.GetRequiredService<UygulamaVeritabani>();
        await vt.Database.MigrateAsync(iptal);

        if (!await vt.Departmanlar.AnyAsync(iptal))
        {
            vt.Departmanlar.AddRange(OrnekDepartmanlar.Select(Departman.Olustur));
            await vt.SaveChangesAsync(iptal);
            log.LogInformation("Ornek departmanlar olusturuldu ({Adet}).", OrnekDepartmanlar.Length);
        }

        var roller = s.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (string rol in Roller.Hepsi)
        {
            if (!await roller.RoleExistsAsync(rol))
            {
                Kontrol(await roller.CreateAsync(new IdentityRole<Guid>(rol)), $"rol {rol}");
            }
        }

        var kullanicilar = s.GetRequiredService<UserManager<Kullanici>>();
        if ((await kullanicilar.GetUsersInRoleAsync(Roller.Admin)).Count > 0)
        {
            return;
        }
        KurucuAdminAyarlari ayar = s.GetRequiredService<IOptions<KurucuAdminAyarlari>>().Value;
        if (string.IsNullOrWhiteSpace(ayar.Eposta) || string.IsNullOrWhiteSpace(ayar.Sifre))
        {
            log.LogWarning("Hic admin yok ve KurucuAdmin:Eposta / KurucuAdmin:Sifre ayarlanmamis; admin paneline girilemez. " +
                "Ayarlayip uygulamayi yeniden baslatin.");
            return;
        }
        var admin = new Kullanici
        {
            UserName = ayar.Eposta, Email = ayar.Eposta, EmailConfirmed = true, AdSoyad = ayar.AdSoyad,
            KayitZamani = s.GetRequiredService<TimeProvider>().GetUtcNow()
        };
        Kontrol(await kullanicilar.CreateAsync(admin, ayar.Sifre), "kurucu admin (sifre kurallara uymuyor olabilir)");
        Kontrol(await kullanicilar.AddToRoleAsync(admin, Roller.Admin), "kurucu admin rolu");
        log.LogInformation("Kurucu admin olusturuldu.");
    }

    // Acilista hata: uygulama yanlis ayarla calismaya devam etmesin, mesaj net olsun.
    private static void Kontrol(IdentityResult sonuc, string ne)
    {
        if (!sonuc.Succeeded)
        {
            throw new InvalidOperationException($"Veritabani hazirlanamadi ({ne}): " +
                string.Join(" ", sonuc.Errors.Select(h => h.Description)));
        }
    }
}
