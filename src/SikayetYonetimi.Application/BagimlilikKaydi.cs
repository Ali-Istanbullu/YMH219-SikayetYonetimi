using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SikayetYonetimi.Application.Maskeleme;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Application.Sikayetler;

namespace SikayetYonetimi.Application;

// Application katmaninin servisleri. API'nin Program.cs'i cagirir (DI container sadece orada kurulur).
// MediatR lisans anahtari koda/repoya YAZILMAZ: MediatR onu MEDIATR_LICENSE_KEY ortam degiskeninden kendisi okur;
// yoksa sadece bir uyari loglar (islevsellik kisitlanmaz).
public static class BagimlilikKaydi
{
    public static IServiceCollection UygulamaKatmaniniEkle(this IServiceCollection servisler)
    {
        servisler.AddMediatR(ayar =>
        {
            ayar.RegisterServicesFromAssembly(typeof(BagimlilikKaydi).Assembly);
            ayar.AddOpenBehavior(typeof(DogrulamaDavranisi<,>));
        });
        servisler.AddValidatorsFromAssembly(typeof(BagimlilikKaydi).Assembly, includeInternalTypes: true);
        servisler.AddSingleton(KisiselVeriMaskeleyici.Varsayilan());
        servisler.AddScoped<OtomatikYonlendirici>();
        return servisler;
    }
}
