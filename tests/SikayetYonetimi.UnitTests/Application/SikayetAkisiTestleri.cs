using SikayetYonetimi.Application.ArkaPlan;
using SikayetYonetimi.Application.Departmanlar;
using SikayetYonetimi.Application.Istatistikler;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Application.Raporlar;
using SikayetYonetimi.Application.Sikayetler;
using SikayetYonetimi.Application.YapayZeka;
using SikayetYonetimi.Contracts.Istatistik;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Contracts.YapayZeka;
using SikayetYonetimi.Domain.Departmanlar;
using SikayetYonetimi.Domain.Ortak;
using SikayetYonetimi.Domain.Sikayetler;
using SikayetYonetimi.UnitTests.Sahteler;

namespace SikayetYonetimi.UnitTests.Application;

// Application komutlari gercek MediatR hattindan (dogrulama dahil) sahte dis servislerle gecer.
[TestClass]
public sealed class SikayetAkisiTestleri
{
    private UygulamaOrtami _o = null!;
    private Departman _teknik = null!;
    private Departman _fatura = null!;
    private readonly Guid _vatandas = Guid.CreateVersion7();
    private readonly Guid _calisan = Guid.CreateVersion7();
    private readonly Guid _admin = Guid.CreateVersion7();

    [TestInitialize]
    public void Hazirla()
    {
        _o = new UygulamaOrtami();
        _teknik = _o.Departmanlar.Ekle("Teknik Destek");
        _fatura = _o.Departmanlar.Ekle("Faturalandırma");
        _o.Kullanici.Ol(_vatandas, KullaniciRolu.Vatandas);
        _o.KullaniciBilgisi.Epostalar[_vatandas] = "vatandas@ornek.com";
    }

    [TestCleanup]
    public void Temizle() => _o.Dispose();

    private void Vatandas() => _o.Kullanici.Ol(_vatandas, KullaniciRolu.Vatandas);
    private void Calisan(Departman d) => _o.Kullanici.Ol(_calisan, KullaniciRolu.Calisan, d.Id);
    private void Admin() => _o.Kullanici.Ol(_admin, KullaniciRolu.Admin);

    // ---------------- Analiz ve kota ----------------

    [TestMethod]
    public async Task Analiz_KisiselVeriMaskelenirGider_SonuctaGeriAcilir_DepartmanEslenir_HakDuser()
    {
        _o.YapayZeka.Analiz = metin => new YapayZekaAnalizi($"Sayın yetkili, {metin}", Duygu.Kizgin, " teknik destek ", null);

        AnalizSonucuDto sonuc = await _o.Gonder(new SikayetAnalizEtKomutu("internet yok, beni 0532 123 45 67 den arayin"));

        Assert.AreEqual("internet yok, beni [TELEFON_1] den arayin", _o.YapayZeka.SonGelenMetin);
        CollectionAssert.AreEquivalent(new[] { "Teknik Destek", "Faturalandırma" }, _o.YapayZeka.SonGelenDepartmanlar.ToArray());
        Assert.AreEqual("Sayın yetkili, internet yok, beni 0532 123 45 67 den arayin", sonuc.DuzeltilmisMetin);
        Assert.AreEqual("Teknik Destek", sonuc.OnerilenDepartmanAdi);
        Assert.AreEqual("Yuksek", sonuc.Oncelik);
        Assert.AreEqual(2, sonuc.KalanHak);
    }

    [TestMethod]
    public async Task Analiz_UcHakBitince_KotaDoldu_YenilenmeZamaniyla()
    {
        for (int i = 0; i < 3; i++)
        {
            await _o.Gonder(new SikayetAnalizEtKomutu($"sorun {i}"));
            _o.Saat.Ilerlet(TimeSpan.FromHours(1));
        }

        KotaDolduHatasi hata = await Assert.ThrowsExactlyAsync<KotaDolduHatasi>(() => _o.Gonder(new SikayetAnalizEtKomutu("dördüncü")));
        Assert.AreEqual(_o.Saat.Simdi.AddHours(-3).AddDays(1), hata.YenilenmeZamani);
        Assert.AreEqual(0, (await _o.Gonder(new KotaDurumuSorgusu())).KalanHak);
    }

    [TestMethod]
    public async Task Analiz_YapayZekaCalismiyor_HakDusmez()
    {
        _o.YapayZeka.Calismiyor = true;

        await Assert.ThrowsExactlyAsync<YapayZekaKullanilamiyorHatasi>(() => _o.Gonder(new SikayetAnalizEtKomutu("sorun")));

        Assert.AreEqual(3, (await _o.Gonder(new KotaDurumuSorgusu())).KalanHak);
    }

    [TestMethod]
    public async Task Analiz_BosMetin_DogrulamaHatasi_YapayZekayaGitmez()
    {
        DogrulamaHatasi hata = await Assert.ThrowsExactlyAsync<DogrulamaHatasi>(() => _o.Gonder(new SikayetAnalizEtKomutu("  ")));

        Assert.IsTrue(hata.AlanHatalari.ContainsKey(nameof(SikayetAnalizEtKomutu.Metin)));
        Assert.IsNull(_o.YapayZeka.SonGelenMetin);
    }

    [TestMethod]
    public async Task Analiz_CalisanYapamaz()
    {
        Calisan(_teknik);

        await Assert.ThrowsExactlyAsync<YetkisizIslemHatasi>(() => _o.Gonder(new SikayetAnalizEtKomutu("sorun")));
    }

    // ---------------- Olusturma ----------------

    [TestMethod]
    public async Task Olustur_AnalizIle_SonucSunucudanAlinir_DepartmanaCanliBildirim()
    {
        _o.YapayZeka.Analiz = _ => new YapayZekaAnalizi("Düzeltilmiş", Duygu.Kizgin, "Teknik Destek", null);
        AnalizSonucuDto analiz = await _o.Gonder(new SikayetAnalizEtKomutu("internet yok"));

        Guid id = await _o.Gonder(new SikayetOlusturKomutu("İnternet", "Vatandaşın onayladığı metin", analiz.AnalizId));

        Sikayet s = _o.Sikayetler.Kayitlar.Single(k => k.Id == id);
        Assert.AreEqual("internet yok", s.OrijinalMetin);
        Assert.AreEqual("Vatandaşın onayladığı metin", s.Metin);
        Assert.AreEqual(Oncelik.Yuksek, s.Oncelik);
        Assert.AreEqual(SikayetDurumu.Departmanda, s.Durum);
        Assert.AreEqual((_teknik.Id, id), _o.CanliBildirim.DepartmanBildirimleri.Single());
        Assert.AreEqual(id, _o.Kullanimlar.Kayitlar.Single().SikayetId);
    }

    [TestMethod]
    public async Task Olustur_AnalizIkinciKezKullanilamaz()
    {
        AnalizSonucuDto analiz = await _o.Gonder(new SikayetAnalizEtKomutu("sorun"));
        await _o.Gonder(new SikayetOlusturKomutu("Başlık", "metin", analiz.AnalizId));

        await Assert.ThrowsExactlyAsync<DomainHatasi>(() => _o.Gonder(new SikayetOlusturKomutu("Başlık", "metin", analiz.AnalizId)));
    }

    [TestMethod]
    public async Task Olustur_BaskasininAnalizi_DomainHatasi()
    {
        AnalizSonucuDto analiz = await _o.Gonder(new SikayetAnalizEtKomutu("sorun"));
        _o.Kullanici.Ol(Guid.CreateVersion7(), KullaniciRolu.Vatandas);

        await Assert.ThrowsExactlyAsync<DomainHatasi>(() => _o.Gonder(new SikayetOlusturKomutu("Başlık", "metin", analiz.AnalizId)));
    }

    [TestMethod]
    public async Task Olustur_AnalizsizYonlendirilmemis_AdmineCanliBildirim()
    {
        Guid id = await _o.Gonder(new SikayetOlusturKomutu("Başlık", "Hakkım bitti, yine de gönderiyorum", null));

        Assert.AreEqual(SikayetDurumu.Yonlendirilmemis, _o.Sikayetler.Kayitlar.Single().Durum);
        Assert.AreEqual(id, _o.CanliBildirim.YonlendirilmemisBildirimleri.Single());
    }

    [TestMethod]
    public async Task Olustur_AnalizsizAmaYapayZekaBuldu_Departmanda_KizginsaYuksek_HakDusmez()
    {
        // Ali kararlari 15.12: yapay zekasiz gonderimde yapay zeka sessizce departmani ve onceligi bulur.
        _o.YapayZeka.Analiz = metin => new YapayZekaAnalizi("degistirilmis metin", Duygu.Kizgin, "teknik destek", null);

        Guid id = await _o.Gonder(new SikayetOlusturKomutu("İnternet", "İnternetim kopuyor, beni 0532 123 45 67 den arayın", null));

        Sikayet s = _o.Sikayetler.Kayitlar.Single();
        Assert.AreEqual(SikayetDurumu.Departmanda, s.Durum);
        Assert.AreEqual(_teknik.Id, s.DepartmanId);
        Assert.AreEqual(Duygu.Kizgin, s.Duygu);
        Assert.AreEqual(Oncelik.Yuksek, s.Oncelik);
        Assert.AreEqual("İnternetim kopuyor, beni 0532 123 45 67 den arayın", s.Metin);   // metin degismez
        Assert.IsFalse(s.YapayZekaKullanildi);
        Assert.AreEqual("İnternetim kopuyor, beni [TELEFON_1] den arayın", _o.YapayZeka.SonGelenMetin);   // maskeli gider
        Assert.IsEmpty(_o.Kullanimlar.Kayitlar);                                       // hak dusmez
        Assert.AreEqual((_teknik.Id, id), _o.CanliBildirim.DepartmanBildirimleri.Single());
    }

    [TestMethod]
    public async Task Olustur_AnalizsizBasitSorun_OtoCozumBekler_KisiselVeriGeriAcilir_CozmediDeyinceDepartmana()
    {
        _o.YapayZeka.Analiz = metin => new YapayZekaAnalizi(metin, Duygu.Notr, "Teknik Destek", "Modemi kapatıp açın; olmazsa [TELEFON_1] aranır.");

        Guid id = await _o.Gonder(new SikayetOlusturKomutu("İnternet", "İnternet yok, numaram 0532 123 45 67", null));

        Sikayet s = _o.Sikayetler.Kayitlar.Single();
        Assert.AreEqual(SikayetDurumu.OtoCozumBekliyor, s.Durum);
        Assert.AreEqual("Modemi kapatıp açın; olmazsa 0532 123 45 67 aranır.", s.OtoCozumMetni);
        Assert.IsFalse(s.YapayZekaKullanildi);
        Assert.IsEmpty(_o.Kullanimlar.Kayitlar);

        await _o.Gonder(new OtoCozumCevaplaKomutu(id, Cozdu: false));
        Assert.AreEqual(SikayetDurumu.Departmanda, s.Durum);
        Assert.AreEqual(_teknik.Id, s.DepartmanId);
    }

    [TestMethod]
    public async Task Olustur_AnalizsizYapayZekaCalismazsa_Yonlendirilmemis_Normal()
    {
        _o.YapayZeka.Calismiyor = true;

        await _o.Gonder(new SikayetOlusturKomutu("Başlık", "metin", null));

        Sikayet s = _o.Sikayetler.Kayitlar.Single();
        Assert.AreEqual(SikayetDurumu.Yonlendirilmemis, s.Durum);
        Assert.IsNull(s.DepartmanId);
        Assert.IsNull(s.Duygu);
        Assert.AreEqual(Oncelik.Normal, s.Oncelik);
    }

    [TestMethod]
    public async Task Olustur_AnalizsizYapayZekaDepartmanUydurursa_Yonlendirilmemis_AmaOncelikKullanilir()
    {
        _o.YapayZeka.Analiz = metin => new YapayZekaAnalizi(metin, Duygu.Kizgin, "Uydurma Birim", null);

        await _o.Gonder(new SikayetOlusturKomutu("Başlık", "metin", null));

        Sikayet s = _o.Sikayetler.Kayitlar.Single();
        Assert.AreEqual(SikayetDurumu.Yonlendirilmemis, s.Durum);
        Assert.IsNull(s.DepartmanId);
        Assert.AreEqual(Oncelik.Yuksek, s.Oncelik);
    }

    // ---------------- Yetki ----------------

    [TestMethod]
    public async Task BaskasininSikayeti_Bulunamadi_BaskaDepartmanCalisani_Bulunamadi()
    {
        _o.YapayZeka.Analiz = _ => new YapayZekaAnalizi("x", Duygu.Notr, "Teknik Destek", null);
        Guid id = await _o.Gonder(new SikayetOlusturKomutu("Başlık", "metin", (await _o.Gonder(new SikayetAnalizEtKomutu("x"))).AnalizId));

        _o.Kullanici.Ol(Guid.CreateVersion7(), KullaniciRolu.Vatandas);
        await Assert.ThrowsExactlyAsync<BulunamadiHatasi>(() => _o.Gonder(new SikayetDetaySorgusu(id)));

        Calisan(_fatura);
        await Assert.ThrowsExactlyAsync<BulunamadiHatasi>(() => _o.Gonder(new SikayetDetaySorgusu(id)));

        Calisan(_teknik);
        Assert.AreEqual("Teknik Destek", (await _o.Gonder(new SikayetDetaySorgusu(id))).DepartmanAdi);
    }

    [TestMethod]
    public async Task Liste_RoleGoreFiltrelenir()
    {
        _o.YapayZeka.Analiz = _ => new YapayZekaAnalizi("x", Duygu.Notr, "Teknik Destek", null);
        await _o.Gonder(new SikayetOlusturKomutu("Teknik", "metin", (await _o.Gonder(new SikayetAnalizEtKomutu("x"))).AnalizId));
        _o.YapayZeka.Calismiyor = true;   // yapay zekasiz gonderimler yonlendirilemesin
        await _o.Gonder(new SikayetOlusturKomutu("Yönlendirilmemiş", "metin", null));
        _o.Kullanici.Ol(Guid.CreateVersion7(), KullaniciRolu.Vatandas);
        await _o.Gonder(new SikayetOlusturKomutu("Başka vatandaş", "metin", null));

        Vatandas();
        Assert.AreEqual(2, (await _o.Gonder(new SikayetlerSorgusu())).Toplam);
        Calisan(_teknik);
        Assert.AreEqual("Teknik", (await _o.Gonder(new SikayetlerSorgusu())).Ogeler.Single().Baslik);
        Admin();
        Assert.AreEqual(3, (await _o.Gonder(new SikayetlerSorgusu())).Toplam);
        Assert.AreEqual(2, (await _o.Gonder(new SikayetlerSorgusu(Durum: SikayetDurumu.Yonlendirilmemis))).Toplam);
    }

    [TestMethod]
    public async Task Liste_CalisanVeAdmindeYuksekOncelikOnce_VatandastaSadeceTarih()
    {
        _o.YapayZeka.Analiz = _ => new YapayZekaAnalizi("x", Duygu.Kizgin, "Teknik Destek", null);
        await _o.Gonder(new SikayetOlusturKomutu("Eski ve kızgın", "metin", (await _o.Gonder(new SikayetAnalizEtKomutu("x"))).AnalizId));
        _o.Saat.Ilerlet(TimeSpan.FromMinutes(5));
        _o.YapayZeka.Analiz = _ => new YapayZekaAnalizi("x", Duygu.Notr, "Teknik Destek", null);
        await _o.Gonder(new SikayetOlusturKomutu("Yeni ve normal", "metin", (await _o.Gonder(new SikayetAnalizEtKomutu("x"))).AnalizId));

        Vatandas();
        Assert.AreEqual("Yeni ve normal", (await _o.Gonder(new SikayetlerSorgusu())).Ogeler[0].Baslik);
        Assert.IsFalse(_o.Sikayetler.SonFiltre!.OncelikOnce);
        Calisan(_teknik);
        Assert.AreEqual("Eski ve kızgın", (await _o.Gonder(new SikayetlerSorgusu())).Ogeler[0].Baslik);
        Admin();
        Assert.AreEqual("Eski ve kızgın", (await _o.Gonder(new SikayetlerSorgusu())).Ogeler[0].Baslik);
        Assert.IsTrue(_o.Sikayetler.SonFiltre!.OncelikOnce);
    }

    // ---------------- Oto-cozum, mesaj, nihai cozum ----------------

    [TestMethod]
    public async Task OtoCozum_Reddet_DepartmanaDuser_CanliBildirim()
    {
        _o.YapayZeka.Analiz = _ => new YapayZekaAnalizi("x", Duygu.Notr, "Teknik Destek", "Modemi yeniden başlatın.");
        Guid id = await _o.Gonder(new SikayetOlusturKomutu("Başlık", "metin", (await _o.Gonder(new SikayetAnalizEtKomutu("x"))).AnalizId));
        Assert.IsEmpty(_o.CanliBildirim.DepartmanBildirimleri);   // oto-cozum beklerken kimseye dusmez

        await _o.Gonder(new OtoCozumCevaplaKomutu(id, Cozdu: false));

        Assert.AreEqual(SikayetDurumu.Departmanda, _o.Sikayetler.Kayitlar.Single().Durum);
        Assert.AreEqual((_teknik.Id, id), _o.CanliBildirim.DepartmanBildirimleri.Single());
    }

    [TestMethod]
    public async Task NihaiCozum_SikayetKapanir_VatandasaMailGider()
    {
        Guid id = await DepartmandaSikayetAc();
        Calisan(_teknik);

        await _o.Gonder(new MesajYazKomutu(id, "Modem modeliniz?"));
        await _o.Gonder(new NihaiCozumYazKomutu(id, "Hattınız yenilendi."));

        Assert.AreEqual(SikayetDurumu.Cozuldu, _o.Sikayetler.Kayitlar.Single().Durum);
        Assert.AreEqual(("vatandas@ornek.com", "Başlık", "Hattınız yenilendi."), _o.Mail.Gonderilenler.Single());
    }

    [TestMethod]
    public async Task NihaiCozum_MailGitmezse_CozumYineKaydedilir()
    {
        Guid id = await DepartmandaSikayetAc();
        Calisan(_teknik);
        _o.Mail.Bozuk = true;

        await _o.Gonder(new NihaiCozumYazKomutu(id, "Çözüldü."));

        Assert.AreEqual(SikayetDurumu.Cozuldu, _o.Sikayetler.Kayitlar.Single().Durum);
    }

    [TestMethod]
    public async Task NihaiCozum_VatandasYazamaz()
    {
        Guid id = await DepartmandaSikayetAc();

        await Assert.ThrowsExactlyAsync<YetkisizIslemHatasi>(() => _o.Gonder(new NihaiCozumYazKomutu(id, "kendim çözdüm")));
    }

    // ---------------- Aktarma ve atama ----------------

    [TestMethod]
    public async Task Aktar_YeniDepartmanaBildirim_PasifDepartmanaAktarilamaz()
    {
        Guid id = await DepartmandaSikayetAc();
        Calisan(_teknik);
        Departman arsiv = _o.Departmanlar.Ekle("Arşiv");
        arsiv.Pasiflestir();

        await Assert.ThrowsExactlyAsync<DomainHatasi>(() => _o.Gonder(new AktarKomutu(id, arsiv.Id, "sebep")));
        await _o.Gonder(new AktarKomutu(id, _fatura.Id, "Fatura konusu"));

        Assert.AreEqual(_fatura.Id, _o.Sikayetler.Kayitlar.Single().DepartmanId);
        Assert.AreEqual(_fatura.Id, _o.CanliBildirim.DepartmanBildirimleri[^1].DepartmanId);
    }

    [TestMethod]
    public async Task Ata_SadeceAdmin()
    {
        Guid id = await _o.Gonder(new SikayetOlusturKomutu("Başlık", "metin", null));

        Calisan(_teknik);
        await Assert.ThrowsExactlyAsync<YetkisizIslemHatasi>(() => _o.Gonder(new DepartmanaAtaKomutu(id, _teknik.Id)));
        Admin();
        await _o.Gonder(new DepartmanaAtaKomutu(id, _teknik.Id));

        Assert.AreEqual(SikayetDurumu.Departmanda, _o.Sikayetler.Kayitlar.Single().Durum);
    }

    // ---------------- Ekler ----------------

    [TestMethod]
    public async Task Ek_PdfKabul_ExeRed_DorduncuReddedilir_DosyaDiskteKalmaz()
    {
        Guid id = await _o.Gonder(new SikayetOlusturKomutu("Başlık", "metin", null));

        await _o.Gonder(new EkYukleKomutu(id, "fatura.pdf", new MemoryStream(DosyaImzasiTestleri.Pdf)));
        await _o.Gonder(new EkYukleKomutu(id, "foto.png", new MemoryStream(DosyaImzasiTestleri.Png)));
        await Assert.ThrowsExactlyAsync<DomainHatasi>(() =>
            _o.Gonder(new EkYukleKomutu(id, "foto.jpg", new MemoryStream(DosyaImzasiTestleri.Exe))));   // ad .jpg, icerik exe
        await _o.Gonder(new EkYukleKomutu(id, "ucuncu.jpg", new MemoryStream(DosyaImzasiTestleri.Jpeg)));
        await Assert.ThrowsExactlyAsync<DomainHatasi>(() =>
            _o.Gonder(new EkYukleKomutu(id, "dorduncu.pdf", new MemoryStream(DosyaImzasiTestleri.Pdf))));

        Assert.HasCount(3, _o.Sikayetler.Kayitlar.Single().Ekler);
        Assert.HasCount(3, _o.Dosyalar.Dosyalar);   // reddedilen 4. dosya diskten silindi
        Assert.AreEqual("application/pdf", _o.Sikayetler.Kayitlar.Single().Ekler[0].IcerikTuru);
    }

    [TestMethod]
    public async Task Ek_5MBdanBuyuk_Reddedilir()
    {
        Guid id = await _o.Gonder(new SikayetOlusturKomutu("Başlık", "metin", null));
        byte[] buyuk = new byte[Ek.EnFazlaBoyut + 1];
        DosyaImzasiTestleri.Pdf.CopyTo(buyuk, 0);

        await Assert.ThrowsExactlyAsync<DomainHatasi>(() => _o.Gonder(new EkYukleKomutu(id, "buyuk.pdf", new MemoryStream(buyuk))));
        Assert.IsEmpty(_o.Dosyalar.Dosyalar);
    }

    [TestMethod]
    public async Task Ek_DepartmanCalisaniIndirebilir()
    {
        Guid id = await DepartmandaSikayetAc();
        EkDto ek = await _o.Gonder(new EkYukleKomutu(id, "fatura.pdf", new MemoryStream(DosyaImzasiTestleri.Pdf)));
        Calisan(_teknik);

        IndirilenEk indirilen = await _o.Gonder(new EkIndirSorgusu(id, ek.Id));
        using var okuyucu = new StreamReader(indirilen.Icerik);

        Assert.AreEqual("fatura.pdf", indirilen.DosyaAdi);
        StringAssert.StartsWith(await okuyucu.ReadToEndAsync(), "%PDF-");
    }

    // ---------------- Kurumsal dil ----------------

    [TestMethod]
    public async Task KurumsalDil_MaskelenirGider_GeriAcilir()
    {
        Calisan(_teknik);

        KurumsalCevapDto cevap = await _o.Gonder(new KurumsalDileCevirKomutu("0532 123 45 67 yi aradık açmadınız"));

        Assert.AreEqual("[TELEFON_1] yi aradık açmadınız", _o.YapayZeka.SonGelenMetin);
        Assert.AreEqual("Sayın vatandaşımız, 0532 123 45 67 yi aradık açmadınız", cevap.Metin);
    }

    // ---------------- Departman yonetimi ----------------

    [TestMethod]
    public async Task Departman_AyniAdIkinciKez_Eklenemez_PasifleriSadeceAdminGorur()
    {
        Admin();
        await Assert.ThrowsExactlyAsync<DomainHatasi>(() => _o.Gonder(new DepartmanKaydetKomutu(null, "teknik destek")));
        await _o.Gonder(new DepartmanKaydetKomutu(_fatura.Id, "Faturalandırma", Aktif: false));

        Assert.HasCount(2, await _o.Gonder(new DepartmanlarSorgusu(SadeceAktif: false)));
        Calisan(_teknik);
        Assert.HasCount(1, await _o.Gonder(new DepartmanlarSorgusu(SadeceAktif: false)));
    }

    // ---------------- Arka plan ve istatistik ----------------

    [TestMethod]
    public async Task ArkaPlan_ZamanAsimiVeTemizlik()
    {
        _o.YapayZeka.Analiz = _ => new YapayZekaAnalizi("x", Duygu.Notr, "Teknik Destek", "Öneri");
        Guid bekleyen = await _o.Gonder(new SikayetOlusturKomutu("Bekleyen", "metin", (await _o.Gonder(new SikayetAnalizEtKomutu("x"))).AnalizId));
        Guid cozulen = await DepartmandaSikayetAc();
        await _o.Gonder(new EkYukleKomutu(cozulen, "a.pdf", new MemoryStream(DosyaImzasiTestleri.Pdf)));
        Calisan(_teknik);
        await _o.Gonder(new NihaiCozumYazKomutu(cozulen, "Çözüldü"));

        _o.Saat.Ilerlet(TimeSpan.FromDays(3));
        Assert.AreEqual(1, await _o.Gonder(new OtoCozumZamanAsimiKomutu()));
        Assert.AreEqual(SikayetDurumu.Departmanda, _o.Sikayetler.Kayitlar.Single(s => s.Id == bekleyen).Durum);

        Assert.AreEqual(0, await _o.Gonder(new EskiSikayetTemizligiKomutu()));   // 90 gun dolmadi
        _o.Saat.Ilerlet(TimeSpan.FromDays(87));
        Assert.AreEqual(1, await _o.Gonder(new EskiSikayetTemizligiKomutu()));
        Assert.IsFalse(_o.Sikayetler.Kayitlar.Any(s => s.Id == cozulen));
        Assert.IsEmpty(_o.Dosyalar.Dosyalar);   // eki de silindi
        Assert.IsTrue(_o.Sikayetler.Kayitlar.Any(s => s.Id == bekleyen));   // acik sikayet silinmez

        Assert.AreEqual(2, await _o.Gonder(new EskiAnalizTemizligiKomutu()));   // 2 gunden eski iki analiz
        Assert.IsEmpty(_o.Kullanimlar.Kayitlar);
    }

    // ---------------- PDF istatistik raporu (Ali karari 17.12) ----------------

    [TestMethod]
    public async Task Rapor_TurkiyeGunuIcindekiler_SayilarDepartmanVeListe()
    {
        // Saat 04.12 12:00 UTC = 15:00 TSI. Uc sikayet 04.12'de (biri oto-cozum, biri 6 saatte calisan cozdu, biri acik).
        _o.YapayZeka.Analiz = _ => new YapayZekaAnalizi("x", Duygu.Kizgin, "Teknik Destek", "Öneri");
        Guid oto = await _o.Gonder(new SikayetOlusturKomutu("Oto", "metin", (await _o.Gonder(new SikayetAnalizEtKomutu("x"))).AnalizId));
        await _o.Gonder(new OtoCozumCevaplaKomutu(oto, Cozdu: true));
        Guid nihai = await DepartmandaSikayetAc();
        Calisan(_teknik);
        _o.Saat.Ilerlet(TimeSpan.FromHours(6));
        await _o.Gonder(new NihaiCozumYazKomutu(nihai, "Çözüldü"));
        Vatandas();
        _o.YapayZeka.Calismiyor = true;
        await _o.Gonder(new SikayetOlusturKomutu("Açık", "metin", null));
        // 04.12 21:30 UTC = 05.12 00:30 TSI: Turkiye'de ertesi gun, rapora GIRMEZ.
        _o.Saat.Simdi = new DateTimeOffset(2026, 12, 4, 21, 30, 0, TimeSpan.Zero);
        await _o.Gonder(new SikayetOlusturKomutu("Gece yarısından sonra", "metin", null));

        Admin();
        RaporDosyasi dosya = await _o.Gonder(new IstatistikRaporuSorgusu(new DateOnly(2026, 12, 4), new DateOnly(2026, 12, 4)));

        Assert.AreEqual("sikayet-raporu-20261204-20261204.pdf", dosya.DosyaAdi);
        CollectionAssert.AreEqual("%PDF-sahte"u8.ToArray(), dosya.Icerik);
        IstatistikRaporuVerisi v = _o.PdfUretici.SonVeri!;
        Assert.AreEqual(3, v.ToplamSikayet);
        Assert.AreEqual(2, v.Cozulen);
        Assert.AreEqual(1, v.Acik);
        Assert.AreEqual(1, v.Yonlendirilmemis);
        Assert.AreEqual(1, v.OtoCozumleKapanan);
        Assert.AreEqual(0.5, v.OtoCozumOrani);
        Assert.AreEqual(3.0, v.OrtalamaCozumSaati);   // (0 + 6) / 2
        Assert.AreEqual(new RaporDepartmanSatiri("Teknik Destek", 2, 0, 2, 3.0), v.Departmanlar.Single());
        Assert.AreEqual("Açık", v.Sikayetler[0].Baslik);           // en yeni ustte
        Assert.AreEqual("—", v.Sikayetler[0].Departman);
        Assert.AreEqual(TimeSpan.FromHours(3), v.Sikayetler[0].Olusturma.Offset);   // TSI ile yazilir
        Assert.IsFalse(v.ListeKesildi);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 5, 0, 30, 0, TimeSpan.FromHours(3)), v.UretilmeZamani);

        RaporDosyasi ertesiGun = await _o.Gonder(new IstatistikRaporuSorgusu(new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 5)));
        Assert.AreEqual("Gece yarısından sonra", _o.PdfUretici.SonVeri!.Sikayetler.Single().Baslik);
        Assert.IsNotNull(ertesiGun);
    }

    [TestMethod]
    public async Task Rapor_BosDonem_SifirlarVeBosListe()
    {
        Admin();

        await _o.Gonder(new IstatistikRaporuSorgusu(new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)));

        IstatistikRaporuVerisi v = _o.PdfUretici.SonVeri!;
        Assert.AreEqual(0, v.ToplamSikayet);
        Assert.AreEqual(0, v.OtoCozumOrani);
        Assert.IsNull(v.OrtalamaCozumSaati);
        Assert.IsEmpty(v.Departmanlar);
        Assert.IsEmpty(v.Sikayetler);
    }

    [TestMethod]
    [DataRow(2026, 12, 10, 2026, 12, 9, "Bitiş tarihi başlangıç tarihinden önce olamaz.")]
    [DataRow(2025, 1, 1, 2026, 12, 31, "Rapor aralığı en fazla 366 gün olabilir.")]
    public async Task Rapor_GecersizAralik_DogrulamaHatasi_PdfUretilmez(int y1, int a1, int g1, int y2, int a2, int g2, string beklenen)
    {
        Admin();

        DogrulamaHatasi hata = await Assert.ThrowsExactlyAsync<DogrulamaHatasi>(() =>
            _o.Gonder(new IstatistikRaporuSorgusu(new DateOnly(y1, a1, g1), new DateOnly(y2, a2, g2))));

        CollectionAssert.Contains(hata.AlanHatalari.Values.SelectMany(m => m).ToArray(), beklenen);
        Assert.IsNull(_o.PdfUretici.SonVeri);
    }

    [TestMethod]
    public async Task Rapor_AdminDegilse_Yetkisiz()
    {
        Calisan(_teknik);

        await Assert.ThrowsExactlyAsync<YetkisizIslemHatasi>(() =>
            _o.Gonder(new IstatistikRaporuSorgusu(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31))));
        Assert.IsNull(_o.PdfUretici.SonVeri);
    }

    [TestMethod]
    public async Task Istatistik_DepartmanBazinda_VeOtoCozumOrani()
    {
        _o.YapayZeka.Analiz = _ => new YapayZekaAnalizi("x", Duygu.Notr, "Teknik Destek", "Öneri");
        Guid oto = await _o.Gonder(new SikayetOlusturKomutu("Oto", "metin", (await _o.Gonder(new SikayetAnalizEtKomutu("x"))).AnalizId));
        await _o.Gonder(new OtoCozumCevaplaKomutu(oto, Cozdu: true));
        Guid nihai = await DepartmandaSikayetAc();
        Calisan(_teknik);
        _o.Saat.Ilerlet(TimeSpan.FromHours(6));
        await _o.Gonder(new NihaiCozumYazKomutu(nihai, "Çözüldü"));
        Vatandas();
        _o.YapayZeka.Calismiyor = true;   // yapay zekasiz gonderim yonlendirilemesin
        await _o.Gonder(new SikayetOlusturKomutu("Açık", "metin", null));

        Admin();
        IstatistikDto ist = await _o.Gonder(new IstatistikSorgusu());

        Assert.AreEqual(3, ist.ToplamSikayet);
        Assert.AreEqual(2, ist.ToplamCozulen);
        Assert.AreEqual(1, ist.Yonlendirilmemis);
        Assert.AreEqual(1, ist.OtoCozumleKapanan);
        Assert.AreEqual(0.5, ist.OtoCozumOrani);
        DepartmanIstatistigiDto teknik = ist.Departmanlar.Single();
        Assert.AreEqual(2, teknik.Cozulen);
        Assert.AreEqual(3.0, teknik.OrtalamaCozumSaati);   // (0 saat + 6 saat) / 2
    }

    // Yapay zekanin Teknik Destek'e yonlendirdigi, oto-cozumsuz bir sikayet (vatandas olarak acilir).
    private async Task<Guid> DepartmandaSikayetAc()
    {
        Vatandas();
        Func<string, YapayZekaAnalizi> onceki = _o.YapayZeka.Analiz;
        _o.YapayZeka.Analiz = _ => new YapayZekaAnalizi("x", Duygu.Notr, "Teknik Destek", null);
        Guid id = await _o.Gonder(new SikayetOlusturKomutu("Başlık", "metin", (await _o.Gonder(new SikayetAnalizEtKomutu("x"))).AnalizId));
        _o.YapayZeka.Analiz = onceki;
        return id;
    }
}
