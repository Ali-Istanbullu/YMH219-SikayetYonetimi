using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Infrastructure.Kimlik;

namespace SikayetYonetimi.Api.Kimlik;

// Istegi yapan kullanici, dogrulanmis JWT'nin taleplerinden (sub, role, departman). Talepler imzali oldugu icin
// istemci degistiremez. Giris yapmamis istekte okunursa bug: [Authorize] olmayan uca handler'i yetki isteyen bir
// komut baglanmis demektir.
internal sealed class HttpKullaniciBaglami(IHttpContextAccessor erisim) : IKullaniciBaglami
{
    private System.Security.Claims.ClaimsPrincipal Kullanici =>
        erisim.HttpContext?.User is { Identity.IsAuthenticated: true } k
            ? k
            : throw new InvalidOperationException("Giris yapilmamis istekte kullanici bilgisi istendi.");

    public Guid KullaniciId => Guid.Parse(Talep("sub"));

    public KullaniciRolu Rol => Enum.Parse<KullaniciRolu>(Talep("role"));

    public Guid? DepartmanId => Kullanici.FindFirst(OzelTalepler.Departman)?.Value is { } d ? Guid.Parse(d) : null;

    private string Talep(string ad) =>
        Kullanici.FindFirst(ad)?.Value ?? throw new InvalidOperationException($"JWT'de '{ad}' talebi yok.");
}
