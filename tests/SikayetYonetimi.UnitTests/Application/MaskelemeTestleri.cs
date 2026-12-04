using SikayetYonetimi.Application.Maskeleme;

namespace SikayetYonetimi.UnitTests.Application;

[TestClass]
public sealed class MaskelemeTestleri
{
    private readonly KisiselVeriMaskeleyici _maskeleyici = KisiselVeriMaskeleyici.Varsayilan();

    [TestMethod]
    public void GecerliTc_Maskelenir_GecersizOnBirHaneDokunulmaz()
    {
        // 10000000146: kontrol haneleri dogru (ornek TC). 12345678901: kontrol haneleri yanlis (siparis no gibi).
        MaskeliMetin m = _maskeleyici.Maskele("TC: 10000000146, sipariş no: 12345678901");

        Assert.AreEqual("TC: [TC_1], sipariş no: 12345678901", m.Metin);
    }

    [TestMethod]
    [DataRow("0532 123 45 67")]
    [DataRow("05321234567")]
    [DataRow("+90 532 123 45 67")]
    [DataRow("0090 (212) 555-12-34")]
    [DataRow("5321234567")]
    public void Telefon_FarkliYazimlar_Maskelenir(string telefon)
    {
        MaskeliMetin m = _maskeleyici.Maskele($"beni {telefon} numarasından arayın");

        Assert.AreEqual("beni [TELEFON_1] numarasından arayın", m.Metin);
        Assert.AreEqual(telefon, m.Degerler["[TELEFON_1]"]);
    }

    [TestMethod]
    public void EpostaVeIban_Maskelenir_GecersizIbanDokunulmaz()
    {
        MaskeliMetin m = _maskeleyici.Maskele(
            "Mail: ali.veli@ornek.com.tr IBAN: TR33 0006 1005 1978 6457 8413 26, eski: TR33 0006 1005 1978 6457 8413 27");

        StringAssert.Contains(m.Metin, "Mail: [EPOSTA_1]");
        StringAssert.Contains(m.Metin, "IBAN: [IBAN_1],");
        StringAssert.Contains(m.Metin, "eski: TR33 0006 1005 1978 6457 8413 27");
    }

    [TestMethod]
    public void IkiTelefon_Numaralanir_GeriAcilinca_AsilDegerlerGelir()
    {
        MaskeliMetin m = _maskeleyici.Maskele("ev 0212 555 12 34, cep 0532 123 45 67");

        Assert.AreEqual("ev [TELEFON_1], cep [TELEFON_2]", m.Metin);
        Assert.AreEqual("Ev: 0212 555 12 34 / Cep: 0532 123 45 67", m.GeriAc("Ev: [TELEFON_1] / Cep: [TELEFON_2]"));
    }

    [TestMethod]
    public void KisiselVeriYok_MetinAyniKalir()
    {
        MaskeliMetin m = _maskeleyici.Maskele("Faturam 2 aydır gelmiyor, 450 TL ödedim.");

        Assert.IsFalse(m.MaskelemeVar);
        Assert.AreEqual("Faturam 2 aydır gelmiyor, 450 TL ödedim.", m.Metin);
    }
}
