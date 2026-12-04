using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace SikayetYonetimi.Infrastructure.Kimlik;

// Erisim anahtari (JWT, HMAC-SHA256, 15 dk) ve yenileme anahtari (64 rastgele bayt) uretir.
public sealed class JwtUretici(IOptions<JwtAyarlari> ayarlar)
{
    private readonly JwtAyarlari _ayarlar = ayarlar.Value;

    public static SymmetricSecurityKey Anahtar(JwtAyarlari ayarlar) => new(Encoding.UTF8.GetBytes(ayarlar.Anahtar));

    public (string Anahtar, DateTimeOffset Bitis) ErisimAnahtariUret(Kullanici kullanici, string rol, DateTimeOffset simdi)
    {
        DateTimeOffset bitis = simdi.AddMinutes(_ayarlar.ErisimSuresiDakika);
        List<Claim> talepler =
        [
            new(JwtRegisteredClaimNames.Sub, kullanici.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, kullanici.Email ?? ""),
            new(JwtRegisteredClaimNames.Name, kullanici.AdSoyad),
            new("role", rol)
        ];
        if (kullanici.DepartmanId is { } departman)
        {
            talepler.Add(new Claim(OzelTalepler.Departman, departman.ToString()));
        }
        var tanim = new SecurityTokenDescriptor
        {
            Issuer = _ayarlar.Yayinci,
            Audience = _ayarlar.Hedef,
            Subject = new ClaimsIdentity(talepler),
            IssuedAt = simdi.UtcDateTime,
            NotBefore = simdi.UtcDateTime,
            Expires = bitis.UtcDateTime,
            SigningCredentials = new SigningCredentials(Anahtar(_ayarlar), SecurityAlgorithms.HmacSha256)
        };
        return (new JsonWebTokenHandler().CreateToken(tanim), bitis);
    }

    // Kullaniciya verilen anahtar ve veritabanina yazilacak ozeti.
    public static (string Anahtar, string Ozet) YenilemeAnahtariUret()
    {
        string anahtar = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        return (anahtar, Ozetle(anahtar));
    }

    public static string Ozetle(string yenilemeAnahtari) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(yenilemeAnahtari)));
}
