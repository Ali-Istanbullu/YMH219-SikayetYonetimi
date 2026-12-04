using SikayetYonetimi.Domain.Ortak;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.UnitTests.Domain;

[TestClass]
public sealed class SikayetTestleri
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Vatandas = Guid.CreateVersion7();
    private static readonly Guid Calisan = Guid.CreateVersion7();
    private static readonly Guid Admin = Guid.CreateVersion7();
    private static readonly Guid Teknik = Guid.CreateVersion7();
    private static readonly Guid Fatura = Guid.CreateVersion7();

    private static Sikayet Yeni(YapayZekaSonucu? yz) =>
        Sikayet.Olustur(Vatandas, "İnternet kesiliyor", "internet surekli kesiliyo", "İnternet sürekli kesiliyor.", yz, T0);

    // ---------------- Olusturma ----------------

    [TestMethod]
    public void YapayZekaYok_Yonlendirilmemis_NormalOncelik()
    {
        Sikayet s = Yeni(null);

        Assert.AreEqual(SikayetDurumu.Yonlendirilmemis, s.Durum);
        Assert.AreEqual(Oncelik.Normal, s.Oncelik);
        Assert.IsFalse(s.YapayZekaKullanildi);
        Assert.IsNull(s.DepartmanId);
        Assert.AreEqual(HareketTuru.Olusturuldu, s.Hareketler.Single().Tur);
    }

    [TestMethod]
    public void KizginVatandas_YuksekOncelik_DepartmandaBaslar()
    {
        Sikayet s = Yeni(new YapayZekaSonucu(Duygu.Kizgin, Teknik, null));

        Assert.AreEqual(Oncelik.Yuksek, s.Oncelik);
        Assert.AreEqual(SikayetDurumu.Departmanda, s.Durum);
        Assert.AreEqual(Teknik, s.DepartmanId);
        Assert.IsTrue(s.YapayZekaKullanildi);
    }

    [TestMethod]
    public void DepartmanBulunamadi_Yonlendirilmemis()
    {
        Assert.AreEqual(SikayetDurumu.Yonlendirilmemis, Yeni(new YapayZekaSonucu(Duygu.Notr, null, null)).Durum);
    }

    [TestMethod]
    public void OtoCozumVar_OtoCozumBekliyor_OrijinalVeOnaylananMetinAyriSaklanir()
    {
        Sikayet s = Yeni(new YapayZekaSonucu(Duygu.Olumsuz, Teknik, "Modemi 30 saniye kapatıp açın."));

        Assert.AreEqual(SikayetDurumu.OtoCozumBekliyor, s.Durum);
        Assert.AreEqual("Modemi 30 saniye kapatıp açın.", s.OtoCozumMetni);
        Assert.AreEqual("internet surekli kesiliyo", s.OrijinalMetin);
        Assert.AreEqual("İnternet sürekli kesiliyor.", s.Metin);
    }

    [TestMethod]
    public void BosBaslik_DomainHatasi()
    {
        Assert.ThrowsExactly<DomainHatasi>(() => Sikayet.Olustur(Vatandas, " ", "metin", "metin", null, T0));
    }

    [TestMethod]
    public void BosVatandas_DomainHatasi()
    {
        Assert.ThrowsExactly<DomainHatasi>(() => Sikayet.Olustur(Guid.Empty, "b", "m", "m", null, T0));
    }

    // ---------------- Oto-cozum ----------------

    [TestMethod]
    public void OtoCozumKabul_Cozuldu_OtoCozumSekliyle()
    {
        Sikayet s = Yeni(new YapayZekaSonucu(Duygu.Notr, Teknik, "Öneri"));

        s.OtoCozumuKabulEt(Vatandas, T0.AddHours(1));

        Assert.AreEqual(SikayetDurumu.Cozuldu, s.Durum);
        Assert.AreEqual(CozumSekli.OtoCozum, s.CozumSekli);
        Assert.AreEqual(T0.AddHours(1), s.CozumZamani);
    }

    [TestMethod]
    public void OtoCozumRed_OnerilenDepartmanaDuser()
    {
        Sikayet s = Yeni(new YapayZekaSonucu(Duygu.Notr, Teknik, "Öneri"));

        s.OtoCozumuReddet(Vatandas, T0.AddHours(1));

        Assert.AreEqual(SikayetDurumu.Departmanda, s.Durum);
        Assert.AreEqual(Teknik, s.DepartmanId);
        Assert.AreEqual(HareketTuru.OtoCozumReddedildi, s.Hareketler[^1].Tur);
    }

    [TestMethod]
    public void OtoCozumRed_DepartmanYoksa_Yonlendirilmemis()
    {
        Sikayet s = Yeni(new YapayZekaSonucu(Duygu.Notr, null, "Öneri"));

        s.OtoCozumuReddet(Vatandas, T0);

        Assert.AreEqual(SikayetDurumu.Yonlendirilmemis, s.Durum);
    }

    [TestMethod]
    public void BaskasininOtoCozumu_KabulEdilemez()
    {
        Sikayet s = Yeni(new YapayZekaSonucu(Duygu.Notr, Teknik, "Öneri"));

        Assert.ThrowsExactly<DomainHatasi>(() => s.OtoCozumuKabulEt(Guid.CreateVersion7(), T0));
    }

    [TestMethod]
    public void ZamanAsimi_3GunDolmadan_Degismez_Dolunca_DepartmanaDuser()
    {
        Sikayet s = Yeni(new YapayZekaSonucu(Duygu.Notr, Teknik, "Öneri"));

        Assert.IsFalse(s.OtoCozumZamanAsiminiUygula(T0.AddDays(3).AddMinutes(-1)));
        Assert.AreEqual(SikayetDurumu.OtoCozumBekliyor, s.Durum);

        Assert.IsTrue(s.OtoCozumZamanAsiminiUygula(T0.AddDays(3)));
        Assert.AreEqual(SikayetDurumu.Departmanda, s.Durum);
        Assert.AreEqual(HareketTuru.OtoCozumZamanAsimi, s.Hareketler[^1].Tur);
        Assert.IsNull(s.Hareketler[^1].KullaniciId);   // sistem yapti
        Assert.IsFalse(s.OtoCozumZamanAsiminiUygula(T0.AddDays(10)));   // ikinci kez bir sey yapmaz
    }

    // ---------------- Departman ----------------

    [TestMethod]
    public void AdminAtar_YonlendirilmemistenDepartmana()
    {
        Sikayet s = Yeni(null);

        s.DepartmanaAta(Fatura, Admin, T0);

        Assert.AreEqual(SikayetDurumu.Departmanda, s.Durum);
        Assert.AreEqual(Fatura, s.DepartmanId);
        Assert.AreEqual(Admin, s.Hareketler[^1].KullaniciId);
    }

    [TestMethod]
    public void OtoCozumBeklerken_Atanamaz()
    {
        Sikayet s = Yeni(new YapayZekaSonucu(Duygu.Notr, Teknik, "Öneri"));

        Assert.ThrowsExactly<DomainHatasi>(() => s.DepartmanaAta(Fatura, Admin, T0));
    }

    [TestMethod]
    public void Aktar_SebepliOlur_GecmisteGorunur()
    {
        Sikayet s = Yeni(new YapayZekaSonucu(Duygu.Notr, Teknik, null));

        s.Aktar(Fatura, "  Fatura itirazı, teknik değil. ", Calisan, T0.AddHours(2));

        SikayetHareketi hareket = s.Hareketler[^1];
        Assert.AreEqual(Fatura, s.DepartmanId);
        Assert.AreEqual(HareketTuru.Aktarildi, hareket.Tur);
        Assert.AreEqual(Teknik, hareket.EskiDepartmanId);
        Assert.AreEqual(Fatura, hareket.YeniDepartmanId);
        Assert.AreEqual("Fatura itirazı, teknik değil.", hareket.Aciklama);
    }

    [TestMethod]
    public void Aktar_SebepsizYaDaAyniDepartmana_DomainHatasi()
    {
        Sikayet s = Yeni(new YapayZekaSonucu(Duygu.Notr, Teknik, null));

        Assert.ThrowsExactly<DomainHatasi>(() => s.Aktar(Fatura, "  ", Calisan, T0));
        Assert.ThrowsExactly<DomainHatasi>(() => s.Aktar(Teknik, "sebep", Calisan, T0));
    }

    // ---------------- Yazisma ve cozum ----------------

    [TestMethod]
    public void Mesajlasma_SonraNihaiCozum_SikayetKapanir()
    {
        Sikayet s = Yeni(new YapayZekaSonucu(Duygu.Notr, Teknik, null));

        s.CalisanMesajiEkle(Calisan, "Modem modelinizi yazar mısınız?", T0.AddHours(1));
        s.VatandasMesajiEkle(Vatandas, "TP-Link Archer C6", T0.AddHours(2));
        Mesaj nihai = s.NihaiCozumYaz(Calisan, "Hattınız yenilendi.", T0.AddHours(3));

        Assert.HasCount(3, s.Mesajlar);
        Assert.IsTrue(nihai.NihaiCozumMu);
        Assert.IsTrue(s.Mesajlar[1].VatandastanMi);
        Assert.AreEqual(SikayetDurumu.Cozuldu, s.Durum);
        Assert.AreEqual(CozumSekli.NihaiCozum, s.CozumSekli);
        Assert.ThrowsExactly<DomainHatasi>(() => s.VatandasMesajiEkle(Vatandas, "teşekkürler", T0.AddHours(4)));
        Assert.ThrowsExactly<DomainHatasi>(() => s.CalisanMesajiEkle(Calisan, "ek bilgi", T0.AddHours(4)));
    }

    [TestMethod]
    public void OtoCozumBeklerken_VatandasMesajYazamaz()
    {
        Sikayet s = Yeni(new YapayZekaSonucu(Duygu.Notr, Teknik, "Öneri"));

        DomainHatasi hata = Assert.ThrowsExactly<DomainHatasi>(() => s.VatandasMesajiEkle(Vatandas, "merhaba", T0));
        StringAssert.Contains(hata.Message, "Çözdü / Çözmedi");
    }

    [TestMethod]
    public void YonlendirilmemisSikayet_CalisanCozemez()
    {
        Assert.ThrowsExactly<DomainHatasi>(() => Yeni(null).NihaiCozumYaz(Calisan, "çözüm", T0));
    }

    // ---------------- Ekler ----------------

    [TestMethod]
    public void Ek_EnFazla3_TurVeBoyutKontrolu()
    {
        Sikayet s = Yeni(null);

        s.EkEkle("fatura.pdf", "application/pdf", 1000, "a");
        s.EkEkle(@"C:\gizli\klasor\foto.JPG", "IMAGE/JPEG", Ek.EnFazlaBoyut, "b");
        s.EkEkle("ekran.png", "image/png", 10, "c");

        Assert.AreEqual("foto.JPG", s.Ekler[1].DosyaAdi);   // yol bilgisi saklanmaz
        Assert.AreEqual("image/jpeg", s.Ekler[1].IcerikTuru);
        Assert.ThrowsExactly<DomainHatasi>(() => s.EkEkle("d.png", "image/png", 10, "d"));
    }

    [TestMethod]
    [DataRow("virus.exe", "application/x-msdownload", 100L)]
    [DataRow("buyuk.pdf", "application/pdf", Ek.EnFazlaBoyut + 1)]
    [DataRow("bos.pdf", "application/pdf", 0L)]
    public void Ek_IzinsizTurYaDaBoyut_DomainHatasi(string ad, string tur, long boyut)
    {
        Assert.ThrowsExactly<DomainHatasi>(() => Yeni(null).EkEkle(ad, tur, boyut, "x"));
    }

    // ---------------- Temizlik ----------------

    [TestMethod]
    public void Silinebilir_SadeceCozulmusVe90GunGecmis()
    {
        Sikayet acik = Yeni(new YapayZekaSonucu(Duygu.Notr, Teknik, null));
        Sikayet cozulmus = Yeni(new YapayZekaSonucu(Duygu.Notr, Teknik, null));
        cozulmus.NihaiCozumYaz(Calisan, "Çözüldü", T0);

        Assert.IsFalse(acik.SilinebilirMi(T0.AddYears(5)));
        Assert.IsFalse(cozulmus.SilinebilirMi(T0.AddDays(90).AddSeconds(-1)));
        Assert.IsTrue(cozulmus.SilinebilirMi(T0.AddDays(90)));
    }
}
