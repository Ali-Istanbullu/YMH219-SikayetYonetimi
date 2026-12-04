using SikayetYonetimi.Domain.Departmanlar;
using SikayetYonetimi.Domain.Ortak;

namespace SikayetYonetimi.UnitTests.Domain;

[TestClass]
public sealed class DepartmanTestleri
{
    [TestMethod]
    public void Olustur_AdKirpilir_AktifBaslar()
    {
        Departman departman = Departman.Olustur("  Teknik Destek ");

        Assert.AreEqual("Teknik Destek", departman.Ad);
        Assert.IsTrue(departman.Aktif);
        Assert.AreNotEqual(Guid.Empty, departman.Id);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow(null)]
    public void Olustur_BosAd_DomainHatasi(string? ad)
    {
        Assert.ThrowsExactly<DomainHatasi>(() => Departman.Olustur(ad!));
    }

    [TestMethod]
    public void Olustur_CokUzunAd_DomainHatasi()
    {
        DomainHatasi hata = Assert.ThrowsExactly<DomainHatasi>(() => Departman.Olustur(new string('a', Departman.AdEnFazla + 1)));
        StringAssert.Contains(hata.Message, "en fazla 100");
    }

    [TestMethod]
    public void Pasiflestir_SonraAktiflestir()
    {
        Departman departman = Departman.Olustur("Faturalandırma");

        departman.Pasiflestir();
        Assert.IsFalse(departman.Aktif);
        departman.Aktiflestir();
        Assert.IsTrue(departman.Aktif);
    }

    [TestMethod]
    public void Esitlik_KimlikleOlur()
    {
        Departman a = Departman.Olustur("A");
        Departman b = Departman.Olustur("A");

        Assert.AreNotEqual(a, b);   // ayni ad, farkli kimlik
        Assert.AreEqual(a, a);
    }
}
