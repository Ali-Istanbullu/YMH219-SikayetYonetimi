using SikayetYonetimi.Domain.YapayZeka;

namespace SikayetYonetimi.UnitTests.Domain;

[TestClass]
public sealed class YapayZekaKotasiTestleri
{
    private static readonly DateTimeOffset Simdi = new(2026, 12, 4, 15, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void HicKullanimYok_UcHak()
    {
        Assert.AreEqual(3, YapayZekaKotasi.KalanHak([], Simdi));
        Assert.IsNull(YapayZekaKotasi.YenilenmeZamani([], Simdi));
    }

    [TestMethod]
    public void Son24SaattekilerSayilir_DahaEskilerSayilmaz()
    {
        DateTimeOffset[] kullanimlar = [Simdi.AddHours(-1), Simdi.AddHours(-23.9), Simdi.AddHours(-24), Simdi.AddDays(-3)];

        Assert.AreEqual(1, YapayZekaKotasi.KalanHak(kullanimlar, Simdi));
    }

    [TestMethod]
    public void HakBitti_EnEskiKullanim24SaatSonraYenilenir()
    {
        DateTimeOffset[] kullanimlar = [Simdi.AddHours(-2), Simdi.AddHours(-10), Simdi.AddHours(-20)];

        Assert.AreEqual(0, YapayZekaKotasi.KalanHak(kullanimlar, Simdi));
        Assert.AreEqual(Simdi.AddHours(4), YapayZekaKotasi.YenilenmeZamani(kullanimlar, Simdi));
        Assert.AreEqual(1, YapayZekaKotasi.KalanHak(kullanimlar, Simdi.AddHours(4)));   // kayan pencere
    }
}
