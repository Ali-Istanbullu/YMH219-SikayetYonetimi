using MediatR;
using Microsoft.Extensions.DependencyInjection;
using SikayetYonetimi.Application;
using SikayetYonetimi.Application.Bildirimler;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Dosyalar;
using SikayetYonetimi.Application.Kimlik;
using SikayetYonetimi.Application.Kullanicilar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Application.Raporlar;
using SikayetYonetimi.Application.YapayZeka;

namespace SikayetYonetimi.UnitTests.Sahteler;

// Application katmanini gercek DI kaydiyla (UygulamaKatmaniniEkle: MediatR + dogrulama hatti) ve sahte dis
// servislerle kurar. Testler komutu IMediator.Send ile gonderir, API'nin yaptigi gibi.
public sealed class UygulamaOrtami : IDisposable
{
    private readonly ServiceProvider _servisler;

    public UygulamaOrtami()
    {
        var servisler = new ServiceCollection();
        servisler.AddLogging();
        servisler.UygulamaKatmaniniEkle();
        servisler.AddSingleton<ISaat>(Saat);
        servisler.AddSingleton<IKullaniciBaglami>(Kullanici);
        servisler.AddSingleton<IIslemBirimi>(IslemBirimi);
        servisler.AddSingleton<ISikayetDeposu>(Sikayetler);
        servisler.AddSingleton<IDepartmanDeposu>(Departmanlar);
        servisler.AddSingleton<IYapayZekaKullanimDeposu>(Kullanimlar);
        servisler.AddSingleton<IYapayZekaServisi>(YapayZeka);
        servisler.AddSingleton<IMailServisi>(Mail);
        servisler.AddSingleton<ICanliBildirim>(CanliBildirim);
        servisler.AddSingleton<IDosyaDeposu>(Dosyalar);
        servisler.AddSingleton<IKullaniciBilgisi>(KullaniciBilgisi);
        servisler.AddSingleton<IKimlikServisi>(new SahteKimlikServisi());
        servisler.AddSingleton<IPdfRaporUretici>(PdfUretici);
        _servisler = servisler.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    public SahteSaat Saat { get; } = new();
    public SahteKullanici Kullanici { get; } = new();
    public SahteIslemBirimi IslemBirimi { get; } = new();
    public SahteSikayetDeposu Sikayetler { get; } = new();
    public SahteDepartmanDeposu Departmanlar { get; } = new();
    public SahteKullanimDeposu Kullanimlar { get; } = new();
    public SahteYapayZeka YapayZeka { get; } = new();
    public SahteMail Mail { get; } = new();
    public SahteCanliBildirim CanliBildirim { get; } = new();
    public SahteDosyaDeposu Dosyalar { get; } = new();
    public SahteKullaniciBilgisi KullaniciBilgisi { get; } = new();
    public SahtePdfRaporUretici PdfUretici { get; } = new();

    public async Task<T> Gonder<T>(IRequest<T> istek)
    {
        using IServiceScope kapsam = _servisler.CreateScope();
        return await kapsam.ServiceProvider.GetRequiredService<IMediator>().Send(istek);
    }

    public async Task Gonder(IRequest istek)
    {
        using IServiceScope kapsam = _servisler.CreateScope();
        await kapsam.ServiceProvider.GetRequiredService<IMediator>().Send(istek);
    }

    public void Dispose() => _servisler.Dispose();
}
