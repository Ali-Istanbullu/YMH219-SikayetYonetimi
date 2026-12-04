using SikayetYonetimi.Domain.Ortak;
using SikayetYonetimi.Domain.Sikayetler;
using SikayetYonetimi.Domain.YapayZeka;

namespace SikayetYonetimi.UnitTests.Domain;

[TestClass]
public sealed class YapayZekaKullanimiTestleri
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Vatandas = Guid.CreateVersion7();

    private static YapayZekaKullanimi Yeni() =>
        new(Vatandas, "orijinal", "düzeltilmiş", new YapayZekaSonucu(Duygu.Notr, null, "  "), T0);

    [TestMethod]
    public void BosOtoCozum_NullSaklanir()
    {
        Assert.IsNull(Yeni().OtoCozum);
        Assert.IsFalse(Yeni().Sonuc.OtoCozumVar);
    }

    [TestMethod]
    public void BirSaatIcinde_Baglanir_SonraTekrarBaglanamaz()
    {
        YapayZekaKullanimi k = Yeni();
        Guid sikayet = Guid.CreateVersion7();

        k.SikayeteBagla(Vatandas, sikayet, T0.Add(YapayZekaKullanimi.GecerlilikSuresi));

        Assert.AreEqual(sikayet, k.SikayetId);
        Assert.ThrowsExactly<DomainHatasi>(() => k.SikayeteBagla(Vatandas, Guid.CreateVersion7(), T0));
    }

    [TestMethod]
    public void SuresiDolmus_YaDaBaskasinin_Baglanamaz()
    {
        Assert.ThrowsExactly<DomainHatasi>(() => Yeni().SikayeteBagla(Vatandas, Guid.CreateVersion7(), T0.AddHours(1).AddSeconds(1)));
        Assert.ThrowsExactly<DomainHatasi>(() => Yeni().SikayeteBagla(Guid.CreateVersion7(), Guid.CreateVersion7(), T0));
    }
}
