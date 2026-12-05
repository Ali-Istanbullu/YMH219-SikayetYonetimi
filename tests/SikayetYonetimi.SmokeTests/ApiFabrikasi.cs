using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using SikayetYonetimi.Contracts.Bildirimler;
using SikayetYonetimi.Contracts.Kimlik;

namespace SikayetYonetimi.SmokeTests;

// Bellekte calisan gercek API. Ayarlar ortam degiskeni gibi verilir (UseSetting): Program.cs acilista okur.
public sealed class ApiFabrikasi(int kimlikDakikada) : WebApplicationFactory<Program>
{
    public const string AdminEposta = "admin@smoke.test";
    public const string AdminSifre = "Smoke.Admin1";

    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "sikayet-smoke-" + Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Veritabani", Ortam.BaglantiMetni);
        builder.UseSetting("Jwt:Anahtar", Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48)));
        builder.UseSetting("KurucuAdmin:Eposta", AdminEposta);
        builder.UseSetting("KurucuAdmin:Sifre", AdminSifre);
        builder.UseSetting("Smtp:Sunucu", "localhost");
        builder.UseSetting("Smtp:Port", Ortam.SmtpPortu.ToString());
        builder.UseSetting("Web:AdresTabani", "https://web.smoke.test");
        builder.UseSetting("Dosyalar:Klasor", Path.Combine(_klasor, "ekler"));
        builder.UseSetting("Dosyalar:AnahtarKlasoru", Path.Combine(_klasor, "anahtarlar"));
        builder.UseSetting("Loglama:Klasor", Path.Combine(_klasor, "loglar"));
        builder.UseSetting("IstekSiniri:KimlikDakikada", kimlikDakikada.ToString());
    }

    // HTTPS adresli istemci: yenileme cerezi Secure, http'de geri gonderilmezdi.
    public HttpClient Istemci() => CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    public async Task<(HttpClient Istemci, OturumDto Oturum)> GirisYapAsync(string eposta, string sifre)
    {
        HttpClient istemci = Istemci();
        HttpResponseMessage cevap = await istemci.PostAsJsonAsync("/api/v1/kimlik/giris", new GirisIstegi(eposta, sifre));
        await Kontrol.BasariliAsync(cevap);
        OturumDto oturum = (await cevap.Content.ReadFromJsonAsync<OturumDto>())!;
        istemci.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", oturum.ErisimAnahtari);
        return (istemci, oturum);
    }

    public HubConnection HubBaglantisi(string erisimAnahtari) => new HubConnectionBuilder()
        .WithUrl(new Uri(Server.BaseAddress, CanliBildirimAdlari.HubAdresi), o =>
        {
            o.HttpMessageHandlerFactory = _ => Server.CreateHandler();
            o.Transports = Microsoft.AspNetCore.Http.Connections.HttpTransportType.LongPolling;
            o.AccessTokenProvider = () => Task.FromResult<string?>(erisimAnahtari);
        })
        .Build();

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        try { Directory.Delete(_klasor, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
