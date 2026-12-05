using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace SikayetYonetimi.Infrastructure.Veritabani;

// Data Protection anahtar deposu: veritabani. (Microsoft'un EF Core paketiyle ayni isi yapar; ek paket yerine bu kucuk
// sinif.) Tekil servis; DbContext kapsamli oldugu icin her islemde yeni kapsam.
internal sealed class VeritabaniAnahtarDeposu(IServiceScopeFactory kapsamlar) : IXmlRepository
{
    public IReadOnlyCollection<XElement> GetAllElements()
    {
        using IServiceScope kapsam = kapsamlar.CreateScope();
        var vt = kapsam.ServiceProvider.GetRequiredService<UygulamaVeritabani>();
        return [.. vt.VeriKorumaAnahtarlari.Select(a => a.Xml).AsEnumerable().Select(XElement.Parse)];
    }

    public void StoreElement(XElement element, string friendlyName)
    {
        using IServiceScope kapsam = kapsamlar.CreateScope();
        var vt = kapsam.ServiceProvider.GetRequiredService<UygulamaVeritabani>();
        vt.VeriKorumaAnahtarlari.Add(new VeriKorumaAnahtari { Ad = friendlyName, Xml = element.ToString(SaveOptions.DisableFormatting) });
        vt.SaveChanges();
    }
}
