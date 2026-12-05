using Npgsql;

namespace SikayetYonetimi.Infrastructure.Veritabani;

// Veritabani baglanti metni. Iki bicim kabul edilir:
//  - Npgsql bicimi:  Host=...;Port=5432;Database=...;Username=...;Password=...;SSL Mode=Require
//  - Adres bicimi (Neon, Render vb. panellerin verdigi): postgresql://kullanici:sifre@sunucu/veritabani?sslmode=require
// Kerberos (GSS) sifrelemesi kapatilir: kullanilmiyor; acikken Npgsql imajda olmayan Kerberos kutuphanesini arayip her
// acilista hata satiri yaziyordu.
// Uzak sunucu (localhost disi) icin TLS ZORUNLU ve sertifika + sunucu adi DOGRULANIR (VerifyFull): "require" tek basina
// sifreler ama karsidakinin gercekten Neon oldugunu kontrol etmez (araya giren sahte sunucu). Yerel gelistirme
// (localhost, Docker) oldugu gibi kalir.
public static class BaglantiMetni
{
    public static string Hazirla(string metin)
    {
        NpgsqlConnectionStringBuilder ayar = metin.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            || metin.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
            ? AdrestenCevir(new Uri(metin))
            : new NpgsqlConnectionStringBuilder(metin);
        ayar.GssEncryptionMode = GssEncryptionMode.Disable;
        if (!YerelMi(ayar.Host))
        {
            ayar.SslMode = SslMode.VerifyFull;
        }
        return ayar.ConnectionString;
    }

    // Gelistirme: bu bilgisayar ya da ayni Docker agindaki servis adlari (nokta icermeyen ad: "veritabani").
    private static bool YerelMi(string? sunucu) =>
        sunucu is null or "localhost" or "127.0.0.1" or "::1" || !sunucu.Contains('.', StringComparison.Ordinal);

    private static NpgsqlConnectionStringBuilder AdrestenCevir(Uri adres)
    {
        string[] kullanici = adres.UserInfo.Split(':', 2);
        var ayar = new NpgsqlConnectionStringBuilder
        {
            Host = adres.Host,
            Port = adres.IsDefaultPort || adres.Port <= 0 ? 5432 : adres.Port,
            Database = Uri.UnescapeDataString(adres.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(kullanici[0]),
            Password = kullanici.Length > 1 ? Uri.UnescapeDataString(kullanici[1]) : null
        };
        foreach (string parca in adres.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] kv = parca.Split('=', 2);
            string ad = Uri.UnescapeDataString(kv[0]).ToLowerInvariant();
            string deger = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]) : "";
            if (ad == "sslmode")
            {
                ayar.SslMode = deger.ToLowerInvariant() switch
                {
                    "disable" => SslMode.Disable,
                    "allow" => SslMode.Allow,
                    "prefer" => SslMode.Prefer,
                    "verify-ca" => SslMode.VerifyCA,
                    "verify-full" => SslMode.VerifyFull,
                    _ => SslMode.Require
                };
            }
            // channel_binding gibi diger libpq parametreleri Npgsql'de karsiliksiz; varsayilan guvenli davranis kalir.
        }
        return ayar;
    }
}
