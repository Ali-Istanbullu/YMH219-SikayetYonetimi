using Npgsql;
using SikayetYonetimi.Infrastructure.Veritabani;

namespace SikayetYonetimi.UnitTests.Altyapi;

[TestClass]
public sealed class BaglantiMetniTestleri
{
    [TestMethod]
    public void Neon_adres_bicimi_Npgsql_bicimine_cevrilir()
    {
        var ayar = new NpgsqlConnectionStringBuilder(BaglantiMetni.Hazirla(
            "postgresql://sikayet_sahibi:s%40fre%2F1@ep-ornek-123.eu-central-1.aws.neon.tech/sikayet?sslmode=require&channel_binding=require"));

        Assert.AreEqual("ep-ornek-123.eu-central-1.aws.neon.tech", ayar.Host);
        Assert.AreEqual(5432, ayar.Port);
        Assert.AreEqual("sikayet", ayar.Database);
        Assert.AreEqual("sikayet_sahibi", ayar.Username);
        Assert.AreEqual("s@fre/1", ayar.Password);   // adresteki kodlanmis karakterler cozulur
        Assert.AreEqual(SslMode.VerifyFull, ayar.SslMode);   // uzak sunucu: sertifika ve ad dogrulanir
        Assert.AreEqual(GssEncryptionMode.Disable, ayar.GssEncryptionMode);
    }

    [TestMethod]
    public void Npgsql_bicimi_aynen_kalir_sadece_GSS_kapanir()
    {
        var ayar = new NpgsqlConnectionStringBuilder(BaglantiMetni.Hazirla("Host=localhost;Port=5434;Database=sikayet;Username=sikayet;Password=x"));
        Assert.AreEqual("localhost", ayar.Host);
        Assert.AreEqual(5434, ayar.Port);
        Assert.AreEqual(GssEncryptionMode.Disable, ayar.GssEncryptionMode);
    }

    [TestMethod]
    public void Adreste_port_varsa_kullanilir_yerel_sunucuda_TLS_zorlanmaz()
    {
        var ayar = new NpgsqlConnectionStringBuilder(BaglantiMetni.Hazirla("postgres://a:b@localhost:6543/vt"));
        Assert.AreEqual(6543, ayar.Port);
        Assert.AreEqual(SslMode.Prefer, ayar.SslMode);   // yerel: Npgsql varsayilani
    }

    [TestMethod]
    [DataRow("Host=db.ornek.com;Database=vt;Username=a;Password=b;SSL Mode=Disable")]
    [DataRow("postgresql://a:b@db.ornek.com/vt?sslmode=disable")]
    public void Uzak_sunucuda_TLS_kapatilamaz(string metin)
    {
        Assert.AreEqual(SslMode.VerifyFull, new NpgsqlConnectionStringBuilder(BaglantiMetni.Hazirla(metin)).SslMode);
    }
}
