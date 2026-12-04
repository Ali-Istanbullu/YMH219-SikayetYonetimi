namespace SikayetYonetimi.Infrastructure.Tohumlama;

// "KurucuAdmin" bolumu: ilk admin hesabi. SIRDIR (repoya girmez): user-secrets ya da ortam degiskeni
// (KurucuAdmin__Eposta, KurucuAdmin__Sifre, KurucuAdmin__AdSoyad). Admin zaten varsa hicbir sey yapilmaz.
public sealed class KurucuAdminAyarlari
{
    public const string Bolum = "KurucuAdmin";

    public string? Eposta { get; set; }
    public string? Sifre { get; set; }
    public string AdSoyad { get; set; } = "Sistem Yöneticisi";
}
