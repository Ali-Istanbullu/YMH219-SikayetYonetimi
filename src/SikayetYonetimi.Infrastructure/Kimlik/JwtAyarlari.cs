namespace SikayetYonetimi.Infrastructure.Kimlik;

// appsettings "Jwt" bolumu. Anahtar SIRDIR: appsettings.json'a yazilmaz; gelistirmede dotnet user-secrets,
// uretimde ortam degiskeni (Jwt__Anahtar). En az 32 bayt (HMAC-SHA256).
public sealed class JwtAyarlari
{
    public const string Bolum = "Jwt";

    public string Yayinci { get; set; } = "SikayetYonetimi";
    public string Hedef { get; set; } = "SikayetYonetimi";
    public string Anahtar { get; set; } = "";
    public int ErisimSuresiDakika { get; set; } = 15;
    public int YenilemeSuresiGun { get; set; } = 14;   // Ali karari 04.12: her kullanimda yeniden 14 gun
}
