using Microsoft.AspNetCore.Identity;

namespace SikayetYonetimi.Infrastructure.Kimlik;

// ASP.NET Core Identity kullanicisi (vatandas, calisan, admin). Rol Identity'nin rol tablosunda.
// Calisan pasif yapilinca giris yapamaz; kaydi silinmez (yazdigi mesajlar ve gecmis bozulmasin).
public sealed class Kullanici : IdentityUser<Guid>
{
    public string AdSoyad { get; set; } = "";
    public Guid? DepartmanId { get; set; }
    public bool Aktif { get; set; } = true;
    public DateTimeOffset KayitZamani { get; set; }
}
