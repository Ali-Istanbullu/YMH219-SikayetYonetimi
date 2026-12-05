using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Testcontainers.PostgreSql;

namespace SikayetYonetimi.SmokeTests;

// Butun smoke testleri icin bir kez: PostgreSQL ve Mailpit konteynerleri + API. Testler ayni veritabanini paylasir;
// her test kendi benzersiz e-postalariyla calisir (birbirini etkilemez).
[TestClass]
public static class Ortam
{
    private static PostgreSqlContainer? _veritabani;
    private static IContainer? _mail;

    public static ApiFabrikasi Api { get; private set; } = null!;
    public static Posta Posta { get; private set; } = null!;
    public static string BaglantiMetni { get; private set; } = "";
    public static int SmtpPortu { get; private set; }

    [AssemblyInitialize]
    public static async Task BaslatAsync(TestContext baglam)
    {
        _veritabani = new PostgreSqlBuilder("postgres:18").Build();
        _mail = new ContainerBuilder("axllent/mailpit:v1.29")
            .WithPortBinding(1025, true)
            .WithPortBinding(8025, true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(8025).ForPath("/api/v1/info")))
            .Build();
        await Task.WhenAll(_veritabani.StartAsync(), _mail.StartAsync());

        BaglantiMetni = _veritabani.GetConnectionString();
        SmtpPortu = _mail.GetMappedPublicPort(1025);
        Posta = new Posta(new Uri($"http://{_mail.Hostname}:{_mail.GetMappedPublicPort(8025)}"));
        Api = new ApiFabrikasi(kimlikDakikada: 1000);
        _ = Api.Server;   // acilista migration + tohumlama burada calisir
    }

    [AssemblyCleanup]
    public static async Task KapatAsync()
    {
        if (Api is not null) await Api.DisposeAsync();   // baslatma yarida kaldiysa (Docker yok) yok
        if (_veritabani is not null) await _veritabani.DisposeAsync();
        if (_mail is not null) await _mail.DisposeAsync();
    }
}
