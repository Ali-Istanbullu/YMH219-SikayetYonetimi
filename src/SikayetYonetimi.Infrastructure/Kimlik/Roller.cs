namespace SikayetYonetimi.Infrastructure.Kimlik;

// Identity rol adlari = JWT'deki rol degeri = API'deki [Authorize(Roles = ...)] (Application.KullaniciRolu ile ayni adlar).
public static class Roller
{
    public const string Vatandas = "Vatandas";
    public const string Calisan = "Calisan";
    public const string Admin = "Admin";

    public static readonly string[] Hepsi = [Vatandas, Calisan, Admin];
}
