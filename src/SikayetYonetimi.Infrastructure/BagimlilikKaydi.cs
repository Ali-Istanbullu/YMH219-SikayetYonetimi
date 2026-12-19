using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SikayetYonetimi.Application.Bildirimler;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Dosyalar;
using SikayetYonetimi.Application.Kimlik;
using SikayetYonetimi.Application.Kullanicilar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Application.Raporlar;
using SikayetYonetimi.Application.YapayZeka;
using SikayetYonetimi.Infrastructure.ArkaPlan;
using SikayetYonetimi.Infrastructure.Depolar;
using SikayetYonetimi.Infrastructure.Dosyalar;
using SikayetYonetimi.Infrastructure.Kimlik;
using SikayetYonetimi.Infrastructure.Mail;
using SikayetYonetimi.Infrastructure.Raporlar;
using SikayetYonetimi.Infrastructure.Tohumlama;
using SikayetYonetimi.Infrastructure.Veritabani;
using SikayetYonetimi.Infrastructure.YapayZeka;
using SikayetYonetimi.Infrastructure.Zaman;

namespace SikayetYonetimi.Infrastructure;

// Altyapi katmaninin DI kaydi. API (Program.cs) bunu cagirir; ICanliBildirim (SignalR) ve IKullaniciBaglami (JWT)
// API katmaninda kaydedilir.
public static class BagimlilikKaydi
{
    public static IServiceCollection AltyapiKatmaniniEkle(this IServiceCollection servisler, IConfiguration ayarlar)
    {
        string baglanti = ayarlar.GetConnectionString("Veritabani")
            ?? throw new InvalidOperationException("ConnectionStrings:Veritabani ayarlanmamis.");
        string hazirBaglanti = BaglantiMetni.Hazirla(baglanti);   // Neon'un postgresql:// adresi de kabul
        servisler.AddDbContext<UygulamaVeritabani>(o => o.UseNpgsql(hazirBaglanti));
        servisler.AddScoped<IIslemBirimi, IslemBirimi>();
        servisler.AddScoped<ISikayetDeposu, SikayetDeposu>();
        servisler.AddScoped<IDepartmanDeposu, DepartmanDeposu>();
        servisler.AddScoped<IYapayZekaKullanimDeposu, YapayZekaKullanimDeposu>();

        servisler.TryAddSingleton(TimeProvider.System);
        servisler.AddSingleton<ISaat, SistemSaati>();

        KimlikEkle(servisler, ayarlar);

        MailEkle(servisler, ayarlar);

        // Ekler ve Data Protection anahtarlari veritabaninda (sunucu diski kalici degil; Ali karari 05.12).
        servisler.AddScoped<IDosyaDeposu, VeritabaniDosyaDeposu>();
        servisler.AddSingleton<IPdfRaporUretici, QuestPdfRaporUretici>();
        servisler.AddDataProtection().SetApplicationName("SikayetYonetimi");
        servisler.AddOptions<KeyManagementOptions>()
            .Configure<IServiceScopeFactory>((o, kapsamlar) => o.XmlRepository = new VeritabaniAnahtarDeposu(kapsamlar));

        YapayZekaEkle(servisler, ayarlar);

        servisler.AddOptions<KurucuAdminAyarlari>().Bind(ayarlar.GetSection(KurucuAdminAyarlari.Bolum));
        servisler.AddHostedService<OtoCozumZamanAsimiIsi>();
        servisler.AddHostedService<GunlukTemizlikIsi>();
        return servisler;
    }

    private static void KimlikEkle(IServiceCollection servisler, IConfiguration ayarlar)
    {
        servisler.AddOptions<JwtAyarlari>().Bind(ayarlar.GetSection(JwtAyarlari.Bolum))
            .Validate(j => System.Text.Encoding.UTF8.GetByteCount(j.Anahtar) >= 32,
                "Jwt:Anahtar en az 32 bayt olmali (gelistirmede: dotnet user-secrets set \"Jwt:Anahtar\" \"...\").")
            .ValidateOnStart();
        servisler.AddOptions<WebAyarlari>().Bind(ayarlar.GetSection(WebAyarlari.Bolum));

        servisler.AddIdentityCore<Kullanici>(o =>
            {
                // Ali karari 04.12: en az 8, buyuk + kucuk + rakam + ozel karakter.
                o.Password.RequiredLength = 8;
                o.Password.RequireUppercase = true;
                o.Password.RequireLowercase = true;
                o.Password.RequireDigit = true;
                o.Password.RequireNonAlphanumeric = true;
                o.Password.RequiredUniqueChars = 1;
                // Ali karari 04.12: 5 hatali denemede 15 dakika kilit.
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                o.Lockout.AllowedForNewUsers = true;
                o.User.RequireUniqueEmail = true;
                o.User.AllowedUserNameCharacters += "çğıöşüÇĞİÖŞÜ";
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<UygulamaVeritabani>()
            .AddDefaultTokenProviders()
            .AddErrorDescriber<TurkceKimlikHatalari>();
        // E-posta dogrulama / sifre belirleme baglantilari 24 saat gecerli.
        servisler.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(24));

        servisler.AddSingleton<JwtUretici>();
        servisler.AddScoped<IKimlikServisi, KimlikServisi>();
        servisler.AddScoped<IKullaniciBilgisi, KullaniciBilgisi>();
    }

    // Mail:Saglayici = Smtp (varsayilan; gelistirme Mailpit) | Brevo (HTTP API; Render ucretsiz SMTP'yi engelliyor).
    private static void MailEkle(IServiceCollection servisler, IConfiguration ayarlar)
    {
        servisler.AddScoped<IMailServisi, MailServisi>();
        string saglayici = ayarlar["Mail:Saglayici"] ?? "Smtp";
        switch (saglayici)
        {
            case "Smtp":
                servisler.AddOptions<SmtpAyarlari>().Bind(ayarlar.GetSection(SmtpAyarlari.Bolum));
                servisler.AddScoped<IMailGonderici, SmtpMailGonderici>();
                break;
            case "Brevo":
                servisler.AddOptions<BrevoAyarlari>().Bind(ayarlar.GetSection(BrevoAyarlari.Bolum))
                    .Validate(b => !string.IsNullOrWhiteSpace(b.ApiAnahtari), "Brevo:ApiAnahtari ayarlanmamis.")
                    .Validate(b => System.Net.Mail.MailAddress.TryCreate(b.GonderenAdres, out _),
                        "Brevo:GonderenAdres gecerli bir e-posta olmali (Brevo panelinde dogrulanmis adres).")
                    .ValidateOnStart();
                servisler.AddHttpClient<IMailGonderici, BrevoMailGonderici>((saglayiciKapsami, istemci) =>
                {
                    istemci.BaseAddress = saglayiciKapsami
                        .GetRequiredService<Microsoft.Extensions.Options.IOptions<BrevoAyarlari>>().Value.AdresTabani;
                    istemci.Timeout = TimeSpan.FromSeconds(15);
                });
                break;
            default:
                throw new InvalidOperationException($"Mail:Saglayici bilinmiyor: '{saglayici}'. Gecerli degerler: Smtp, Brevo.");
        }
    }

    private static void YapayZekaEkle(IServiceCollection servisler, IConfiguration ayarlar)
    {
        servisler.AddOptions<YapayZekaAyarlari>().Bind(ayarlar.GetSection(YapayZekaAyarlari.Bolum));
        string saglayici = ayarlar[$"{YapayZekaAyarlari.Bolum}:Saglayici"] ?? "Yok";
        switch (saglayici)
        {
            case "Yok":
                servisler.AddSingleton<IYapayZekaServisi, KapaliYapayZekaServisi>();
                break;
            case "Gemini":
                servisler.AddOptions<YapayZekaAyarlari>()
                    .Validate(y => !string.IsNullOrWhiteSpace(y.ApiAnahtari), "YapayZeka:ApiAnahtari ayarlanmamis (Gemini).")
                    .ValidateOnStart();
                servisler.AddHttpClient<IYapayZekaServisi, GeminiYapayZekaServisi>((kapsam, istemci) =>
                {
                    YapayZekaAyarlari y = kapsam.GetRequiredService<Microsoft.Extensions.Options.IOptions<YapayZekaAyarlari>>().Value;
                    istemci.BaseAddress = y.AdresTabani;
                    istemci.Timeout = TimeSpan.FromSeconds(y.ZamanAsimiSaniye);
                });
                break;
            default:
                throw new InvalidOperationException($"YapayZeka:Saglayici bilinmiyor: '{saglayici}'. Gecerli degerler: Yok, Gemini.");
        }
    }
}
