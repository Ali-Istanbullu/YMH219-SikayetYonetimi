using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;
using SikayetYonetimi.Desktop.Core.Api;
using SikayetYonetimi.Desktop.Core.Bildirimler;
using SikayetYonetimi.Desktop.Core.GorunumModelleri;
using SikayetYonetimi.Desktop.Core.Gunluk;
using SikayetYonetimi.Desktop.Core.Oturum;
using SikayetYonetimi.Desktop.Formlar;
using SikayetYonetimi.Desktop.Platform;

namespace SikayetYonetimi.Desktop;

// ================================================================================
//  SIKAYET YONETIMI MASAUSTU BASLANGIC NOKTASI ve "KOMPOZISYON KOKU"
//   1) Genel hata yakalayici ve log
//   2) Gorunum: WXI temasi, Windows'un acik/koyu ayarini izler; DevExpress dugme metinleri Turkce
//   3) Siniflar birbirine baglanir: DI container SADECE burada kurulur
//   4) "Beni hatirla" varsa sifresiz giris, yoksa giris ekrani -> ana pencere. Cikis yapilirsa giris ekranina donulur.
// ================================================================================
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var genelHataYakalayici = new GenelHataYakalayici();
        genelHataYakalayici.Kur();

        ApplicationConfiguration.Initialize();
        WindowsFormsSettings.TrackWindowsAppMode = DevExpress.Utils.DefaultBoolean.True;
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);
        TurkceMetinler.Kur();

        using var gunlukcu = new SerilogGunlukcu(LogDosyasi());
        genelHataYakalayici.GunlukcuyuAta(gunlukcu);
        gunlukcu.Bilgi($"Sikayet Yonetimi {Application.ProductVersion} acildi.");

        try
        {
            using ServiceProvider servisler = ServisleriKur(gunlukcu);
            Calistir(servisler);
        }
        catch (Exception hata) when (!DerlemeModu.HataAyiklamaMi)   // Debug'da debugger dursun
        {
            gunlukcu.Hata(hata, "Uygulama baslatilamadi.");
            XtraMessageBox.Show("Uygulama başlatılamadı. Ayrıntı log dosyasında.", GenelHataYakalayici.Baslik,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            gunlukcu.Bilgi("Sikayet Yonetimi kapandi.");
        }
    }

    private static void Calistir(ServiceProvider servisler)
    {
        OturumYoneticisi oturum = servisler.GetRequiredService<OturumYoneticisi>();
        bool otomatikDene = true;
        while (true)
        {
            bool girildi = otomatikDene && KayitliOturumlaGir(oturum);
            otomatikDene = false;
            if (!girildi)
            {
                using var giris = servisler.GetRequiredService<GirisFormu>();
                if (giris.ShowDialog() != DialogResult.OK) return;   // giris ekrani kapatildi
            }

            // Her oturumda yeni ana pencere ve yeni canli baglanti (onceki kullanicinin hicbir seyi kalmasin).
            AsyncServiceScope kapsam = servisler.CreateAsyncScope();
            bool cikisYapildi;
            try
            {
                var ana = kapsam.ServiceProvider.GetRequiredService<AnaForm>();
                Application.Run(ana);
                cikisYapildi = ana.CikisYapildi;
            }
            finally
            {
                // Canli baglanti asenkron kapanir; arayuz is parcacigi artik mesaj islemedigi icin is parcacigi havuzunda beklenir.
                Task.Run(() => kapsam.DisposeAsync().AsTask()).GetAwaiter().GetResult();
            }
            if (!cikisYapildi) return;   // pencere kapatildi: uygulama kapanir, "Beni hatirla" kalir
        }
    }

    // Acilista kayitli oturum: sunucuya ulasilamazsa kullanici bilgilendirilir, giris ekrani acilir (kayit silinmez).
    private static bool KayitliOturumlaGir(OturumYoneticisi oturum)
    {
        try
        {
            return Task.Run(() => oturum.KayitliOturumlaGirAsync()).GetAwaiter().GetResult() is not null;
        }
        catch (ApiHatasi hata)
        {
            XtraMessageBox.Show(hata.Message, GenelHataYakalayici.Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    // ================= DI KURULUMU =================
    // Uygulama boyunca tek: log, API istemcisi (oturum anahtarlari onda), oturum. Oturum basina (kapsam): ana pencere ve
    // canli baglanti. Her acilista yeni: ViewModel'ler ve formlar.
    internal static ServiceProvider ServisleriKur(IGunlukcu gunlukcu)
    {
        var servisler = new ServiceCollection();

        servisler.AddSingleton(gunlukcu);
        servisler.AddSingleton<HttpMessageHandler>(_ => new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) });
        servisler.AddSingleton<ApiIstemcisi>();
        servisler.AddSingleton<IOturumKasasi>(s => new DpapiOturumKasasi(UygulamaYollari.OturumDosyasi(), s.GetRequiredService<IGunlukcu>()));
        servisler.AddSingleton(s => new AyarDeposu(UygulamaYollari.AyarDosyasi(), s.GetRequiredService<IGunlukcu>()));
        servisler.AddSingleton<OturumYoneticisi>();

        servisler.AddScoped<ICanliBildirimIstemcisi>(s => new CanliBildirimIstemcisi(s.GetRequiredService<ApiIstemcisi>(), s.GetRequiredService<IGunlukcu>()));
        servisler.AddScoped<AnaGorunumModeli>();
        servisler.AddScoped<AnaForm>();

        servisler.AddTransient<GirisGorunumModeli>();
        servisler.AddTransient<GirisFormu>();
        servisler.AddTransient<BiletDetayGorunumModeli>();
        servisler.AddTransient<DepartmanlarGorunumModeli>();
        servisler.AddTransient<CalisanlarGorunumModeli>();
        servisler.AddTransient<IstatistikGorunumModeli>();

        return servisler.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private static string LogDosyasi()
    {
        try
        {
            return UygulamaYollari.GunlukDosyasi();
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            return Path.Combine(Path.GetTempPath(), "SikayetYonetimi", "sikayetyonetimi.log");
        }
    }
}
