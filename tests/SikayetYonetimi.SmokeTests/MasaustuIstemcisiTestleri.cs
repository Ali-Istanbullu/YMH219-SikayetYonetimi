using System.Net.Http.Json;
using System.Threading.Channels;
using SikayetYonetimi.Contracts.Bildirimler;
using SikayetYonetimi.Contracts.Departmanlar;
using SikayetYonetimi.Contracts.Kimlik;
using SikayetYonetimi.Contracts.Ortak;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Desktop.Core.Api;
using SikayetYonetimi.Desktop.Core.Bildirimler;
using SikayetYonetimi.Desktop.Core.GorunumModelleri;
using SikayetYonetimi.Desktop.Core.Gunluk;
using SikayetYonetimi.Desktop.Core.Oturum;

namespace SikayetYonetimi.SmokeTests;

// Masaustu uygulamasinin arayuz disindaki kismi (API + SignalR istemcisi, oturum, ViewModel'ler) gercek API'ye karsi.
// Formlar Windows'ta; buradaki zincir formlarin cagirdigi zincirin aynisi.
[TestClass]
public sealed class MasaustuIstemcisiTestleri
{
    private readonly List<IDisposable> _atilacaklar = [];
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "sikayet-masaustu-" + Guid.NewGuid().ToString("N"));

    [TestCleanup]
    public void Temizle()
    {
        _atilacaklar.ForEach(a => a.Dispose());
        try { Directory.Delete(_klasor, true); } catch (DirectoryNotFoundException) { }
    }

    // Masaustundeki gibi: istemci + oturum yoneticisi. Kasa paylasilirsa "uygulama kapatilip acildi" olur.
    private (ApiIstemcisi Api, OturumYoneticisi Oturum) Masaustu(KasaBellekte kasa)
    {
        var api = new ApiIstemcisi(Ortam.Api.Server.CreateHandler());
        _atilacaklar.Add(api);
        return (api, new OturumYoneticisi(api, kasa, new AyarDeposu(Path.Combine(_klasor, "ayarlar.json"), new Sessiz()), new Sessiz()));
    }

    private const string Sunucu = "http://localhost";   // TestServer; gercekte https://sunucu

    [TestMethod]
    public async Task Admin_calisan_acar_calisan_canli_bildirimle_bileti_alir_ve_cozer()
    {
        // Admin masaustunden: calisan ac.
        (ApiIstemcisi adminApi, OturumYoneticisi admin) = Masaustu(new KasaBellekte());
        await admin.GirisYapAsync(Sunucu, ApiFabrikasi.AdminEposta, ApiFabrikasi.AdminSifre, beniHatirla: false);
        Assert.IsTrue(admin.AdminMi);
        var departmanlar = new DepartmanlarGorunumModeli(adminApi);
        Assert.IsTrue(await departmanlar.YukleAsync());
        DepartmanDto kargo = departmanlar.Departmanlar.Single(d => d.Ad == "Kargo ve Teslimat");

        var calisanlar = new CalisanlarGorunumModeli(adminApi);
        await calisanlar.YukleAsync();
        string eposta = Kontrol.YeniEposta("masaustu-calisan");
        Assert.IsTrue(await calisanlar.OlusturAsync("Zeynep Demir", eposta, kargo.Id), calisanlar.Hata);
        (Guid calisanId, string kod) = Posta.BaglantiCoz(await Ortam.Posta.BekleAsync(eposta, "şifrenizi belirleyin"));
        await Kontrol.BasariliAsync(await Ortam.Api.Istemci().PostAsJsonAsync("/api/v1/kimlik/sifre", new SifreBelirleIstegi(calisanId, kod, "Calisan.Sifre1")));

        // Calisan masaustunden, "Beni hatirla" ile.
        var kasa = new KasaBellekte();
        (ApiIstemcisi calisanApi, OturumYoneticisi calisan) = Masaustu(kasa);
        var giris = new GirisGorunumModeli(calisan, new AyarDeposu(Path.Combine(_klasor, "yok.json"), new Sessiz()))
        {
            SunucuAdresi = Sunucu, Eposta = eposta, Sifre = "Calisan.Sifre1", BeniHatirla = true
        };
        Assert.IsTrue(await giris.GirisYapAsync(), giris.Hata);
        Assert.IsNotNull(kasa.Kayit);

        Channel<SikayetBildirimiDto> kutu = Channel.CreateUnbounded<SikayetBildirimiDto>();
        await using var canli = new CanliBildirimIstemcisi(calisanApi, new Sessiz(), o =>
        {
            o.HttpMessageHandlerFactory = _ => Ortam.Api.Server.CreateHandler();
            o.Transports = Microsoft.AspNetCore.Http.Connections.HttpTransportType.LongPolling;
        });
        canli.SikayetDustu += b => kutu.Writer.TryWrite(b);
        await canli.BaslatAsync(CancellationToken.None);

        // Vatandas sikayet eder (AI'siz -> Yonlendirilmemis); admin masaustunden kuyruktan atar.
        (string vatandasEposta, _) = await Yardimci.VatandasAcAsync();
        (HttpClient vatandas, _) = await Ortam.Api.GirisYapAsync(vatandasEposta, Yardimci.VatandasSifresi);
        HttpResponseMessage olustur = await vatandas.PostAsJsonAsync("/api/v1/sikayetler",
            new SikayetOlusturIstegi("Kargo kayboldu", "Kargom iki haftadır ortada yok.", null));
        Guid sikayetId = (await olustur.Content.ReadFromJsonAsync<OlusturulanKayitDto>())!.Id;

        var kuyruk = new BiletlerGorunumModeli(adminApi) { YonlendirilmemisKuyrugu = true };
        await kuyruk.YukleAsync();
        Assert.IsTrue(kuyruk.Biletler.Any(b => b.Id == sikayetId));
        var adminDetay = new BiletDetayGorunumModeli(adminApi, admin);
        await adminDetay.YukleAsync(sikayetId);
        Assert.IsTrue(adminDetay.AtayabilirMi);
        adminDetay.SeciliDepartmanId = kargo.Id;
        Assert.IsTrue(await adminDetay.DepartmanaAtaAsync(), adminDetay.Hata);

        using (var zaman = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
        {
            SikayetBildirimiDto bildirim = await kutu.Reader.ReadAsync(zaman.Token);
            Assert.AreEqual(sikayetId, bildirim.SikayetId);
        }

        // Calisan listesinde gorur, cevaplar, cozer.
        var biletler = new BiletlerGorunumModeli(calisanApi);
        await biletler.YukleAsync();
        Assert.AreEqual("Departmanda", biletler.Biletler.Single(b => b.Id == sikayetId).Durum);
        var detay = new BiletDetayGorunumModeli(calisanApi, calisan);
        await detay.YukleAsync(sikayetId);
        detay.Cevap = "Kargonuzu takibe aldık.";
        Assert.IsTrue(await detay.MesajGonderAsync(), detay.Hata);
        detay.Cevap = "Kargonuz bulundu, yarın teslim edilecek.";
        Assert.IsTrue(await detay.NihaiCozumGonderAsync(), detay.Hata);
        Assert.AreEqual("Cozuldu", detay.Detay!.Durum);
        StringAssert.Contains(await Ortam.Posta.BekleAsync(vatandasEposta, "çözüldü"), "yarın teslim edilecek");

        // Uygulama kapatilip acildi: kayitli anahtarla sifresiz giris; anahtar yine degisir.
        string eskiAnahtar = kasa.Kayit!.YenilemeAnahtari;
        (_, OturumYoneticisi yeniden) = Masaustu(kasa);
        KullaniciDto? kullanici = await yeniden.KayitliOturumlaGirAsync();
        Assert.AreEqual(eposta, kullanici?.Eposta);
        Assert.AreNotEqual(eskiAnahtar, kasa.Kayit!.YenilemeAnahtari);

        // Istatistik admin ekraninda.
        var istatistik = new IstatistikGorunumModeli(adminApi);
        Assert.IsTrue(await istatistik.YukleAsync());
        Assert.IsGreaterThanOrEqualTo(1, istatistik.Istatistik!.Departmanlar.Single(d => d.DepartmanAdi == "Kargo ve Teslimat").Cozulen);
    }

    [TestMethod]
    public async Task Vatandas_masaustune_giremez()
    {
        (string eposta, _) = await Yardimci.VatandasAcAsync();
        (_, OturumYoneticisi oturum) = Masaustu(new KasaBellekte());
        ApiHatasi hata = await Assert.ThrowsExactlyAsync<ApiHatasi>(() =>
            oturum.GirisYapAsync(Sunucu, eposta, Yardimci.VatandasSifresi, beniHatirla: true));
        StringAssert.Contains(hata.Message, "web sitesini");
    }

    private sealed class KasaBellekte : IOturumKasasi
    {
        public KayitliOturum? Kayit { get; private set; }
        public KayitliOturum? Oku() => Kayit;
        public void Kaydet(KayitliOturum oturum) => Kayit = oturum;
        public void Sil() => Kayit = null;
    }

    private sealed class Sessiz : IGunlukcu
    {
        public void Bilgi(string mesaj) { }
        public void Uyari(string mesaj) { }
        public void Hata(Exception hata, string mesaj) { }
    }
}
