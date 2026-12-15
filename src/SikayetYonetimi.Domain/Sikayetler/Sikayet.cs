using SikayetYonetimi.Domain.Ortak;

namespace SikayetYonetimi.Domain.Sikayetler;

// Sikayet (bilet) ve yasam dongusunun kurallari. Mesaj, ek ve gecmis sadece buradan eklenir (kapsulleme):
// durum gecisleri tek yerde kontrol edilir, disaridan "Durum = Cozuldu" yazilamaz.
//
//  Olusturma:  yapay zeka yok / hak yok          -> Yonlendirilmemis, Normal oncelik
//              yapay zeka oto-cozum onerdi        -> OtoCozumBekliyor (onerilen departman saklanir)
//              yapay zeka departman buldu         -> Departmanda
//              yapay zeka departman bulamadi      -> Yonlendirilmemis
//  OtoCozumBekliyor: "Cozdu" -> Cozuldu | "Cozmedi" ya da 3 gun cevap yok -> Departmanda / Yonlendirilmemis
//  Departmanda / Yonlendirilmemis: atama, aktarma (sebepli), mesajlasma, nihai cozum -> Cozuldu
//  Cozuldu: degismez; 90 gun sonra ekleriyle silinir.
public sealed class Sikayet : Varlik
{
    public const int BaslikEnFazla = 200;
    public const int MetinEnFazla = 5000;
    public const int OtoCozumEnFazla = 4000;
    public const int EnFazlaEkSayisi = 3;
    public static readonly TimeSpan OtoCozumBeklemeSuresi = TimeSpan.FromDays(3);
    public static readonly TimeSpan SaklamaSuresi = TimeSpan.FromDays(90);

    private readonly List<Mesaj> _mesajlar = [];
    private readonly List<Ek> _ekler = [];
    private readonly List<SikayetHareketi> _hareketler = [];

    // EF Core icin (veritabanindan okurken).
    private Sikayet()
    {
        Baslik = "";
        OrijinalMetin = "";
        Metin = "";
    }

    private Sikayet(Guid vatandasId, string baslik, string orijinalMetin, string metin, DateTimeOffset zaman)
    {
        VatandasId = Kontrol.Kimlik(vatandasId, "Vatandaş");
        Baslik = Kontrol.Metin(baslik, "Başlık", BaslikEnFazla);
        OrijinalMetin = Kontrol.Metin(orijinalMetin, "Şikayet metni", MetinEnFazla);
        Metin = Kontrol.Metin(metin, "Şikayet metni", MetinEnFazla);
        OlusturmaZamani = zaman;
    }

    public Guid VatandasId { get; private set; }
    public string Baslik { get; private set; }
    public string OrijinalMetin { get; private set; }   // vatandasin yazdigi
    public string Metin { get; private set; }           // vatandasin onayladigi (yapay zekanin duzelttigi ya da ayni)
    public Oncelik Oncelik { get; private set; }
    public Duygu? Duygu { get; private set; }
    public Guid? DepartmanId { get; private set; }
    public SikayetDurumu Durum { get; private set; }
    public string? OtoCozumMetni { get; private set; }
    public bool YapayZekaKullanildi { get; private set; }
    public DateTimeOffset OlusturmaZamani { get; private set; }
    public DateTimeOffset? CozumZamani { get; private set; }
    public CozumSekli? CozumSekli { get; private set; }

    public IReadOnlyList<Mesaj> Mesajlar => _mesajlar;
    public IReadOnlyList<Ek> Ekler => _ekler;
    public IReadOnlyList<SikayetHareketi> Hareketler => _hareketler;

    // yapayZeka null: vatandas yapay zekayi kullanmadi (istemedi, hakki bitti ya da servis calismiyor). Sikayet yine
    // alinir. otomatik: yapay zekanin sessizce buldugu departman, duygu/oncelik ve oto-cozum (Ali kararlari 15.12);
    // yoksa Yonlendirilmemis (admin atar) ve Normal.
    public static Sikayet Olustur(Guid vatandasId, string baslik, string orijinalMetin, string onaylananMetin,
        YapayZekaSonucu? yapayZeka, DateTimeOffset zaman, OtomatikSiniflama? otomatik = null)
    {
        var sikayet = new Sikayet(vatandasId, baslik, orijinalMetin, onaylananMetin, zaman);
        if (yapayZeka is not null)
        {
            sikayet.YapayZekaKullanildi = true;
            sikayet.Siniflandir(yapayZeka.Duygu, yapayZeka.Oncelik, yapayZeka.OnerilenDepartmanId,
                yapayZeka.OtoCozumVar ? yapayZeka.OtoCozum : null);
        }
        else if (otomatik is not null)
        {
            sikayet.Siniflandir(otomatik.Duygu, otomatik.Oncelik, otomatik.DepartmanId, otomatik.OtoCozumVar ? otomatik.OtoCozum : null);
        }
        else
        {
            sikayet.Siniflandir(null, Oncelik.Normal, null, null);
        }
        sikayet.HareketEkle(HareketTuru.Olusturuldu, vatandasId, null, sikayet.DepartmanId, null, zaman);
        return sikayet;
    }

    private void Siniflandir(Duygu? duygu, Oncelik oncelik, Guid? departmanId, string? otoCozum)
    {
        Duygu = duygu;
        Oncelik = oncelik;
        DepartmanId = departmanId;
        if (otoCozum is not null)
        {
            OtoCozumMetni = Kontrol.Metin(otoCozum, "Otomatik çözüm", OtoCozumEnFazla);
            Durum = SikayetDurumu.OtoCozumBekliyor;
        }
        else
        {
            Durum = DepartmanId is null ? SikayetDurumu.Yonlendirilmemis : SikayetDurumu.Departmanda;
        }
    }

    // ---------------- Oto-cozum (vatandas) ----------------

    public void OtoCozumuKabulEt(Guid vatandasId, DateTimeOffset zaman)
    {
        SahibiMi(vatandasId);
        DurumGerekli(SikayetDurumu.OtoCozumBekliyor, "Bu şikayet için bekleyen bir otomatik çözüm yok.");
        Coz(Sikayetler.CozumSekli.OtoCozum, zaman);
        HareketEkle(HareketTuru.OtoCozumKabulEdildi, vatandasId, DepartmanId, null, null, zaman);
    }

    public void OtoCozumuReddet(Guid vatandasId, DateTimeOffset zaman)
    {
        SahibiMi(vatandasId);
        DurumGerekli(SikayetDurumu.OtoCozumBekliyor, "Bu şikayet için bekleyen bir otomatik çözüm yok.");
        DepartmanaDusur();
        HareketEkle(HareketTuru.OtoCozumReddedildi, vatandasId, null, DepartmanId, null, zaman);
    }

    // Arka plan servisi cagirir: 3 gun "Cozdu / Cozmedi" cevabi gelmediyse departmana duser. Sure dolmadiysa false.
    public bool OtoCozumZamanAsiminiUygula(DateTimeOffset simdi)
    {
        if (Durum != SikayetDurumu.OtoCozumBekliyor || simdi - OlusturmaZamani < OtoCozumBeklemeSuresi)
        {
            return false;
        }
        DepartmanaDusur();
        HareketEkle(HareketTuru.OtoCozumZamanAsimi, null, null, DepartmanId, null, simdi);
        return true;
    }

    // ---------------- Departman (admin / calisan) ----------------

    // Admin: Yonlendirilmemis ya da Departmanda olan sikayeti bir departmana atar.
    public void DepartmanaAta(Guid departmanId, Guid adminId, DateTimeOffset zaman)
    {
        AcikOlmali();
        DurumDegil(SikayetDurumu.OtoCozumBekliyor, "Otomatik çözüm cevabı beklenirken departman değiştirilemez.");
        Kontrol.Kimlik(departmanId, "Departman");
        if (DepartmanId == departmanId && Durum == SikayetDurumu.Departmanda)
        {
            throw new DomainHatasi("Şikayet zaten bu departmanda.");
        }
        Guid? eski = DepartmanId;
        DepartmanId = departmanId;
        Durum = SikayetDurumu.Departmanda;
        HareketEkle(HareketTuru.DepartmanaAtandi, adminId, eski, departmanId, null, zaman);
    }

    // Calisan: kendi departmanindaki sikayeti sebep yazarak baska departmana aktarir (Ali karari 04.12).
    public void Aktar(Guid yeniDepartmanId, string sebep, Guid calisanId, DateTimeOffset zaman)
    {
        DurumGerekli(SikayetDurumu.Departmanda, "Sadece departmandaki açık bir şikayet aktarılabilir.");
        Kontrol.Kimlik(yeniDepartmanId, "Departman");
        if (yeniDepartmanId == DepartmanId)
        {
            throw new DomainHatasi("Şikayet zaten bu departmanda.");
        }
        string kontrolluSebep = Kontrol.Metin(sebep, "Aktarma sebebi", SikayetHareketi.AciklamaEnFazla);
        Guid? eski = DepartmanId;
        DepartmanId = yeniDepartmanId;
        HareketEkle(HareketTuru.Aktarildi, calisanId, eski, yeniDepartmanId, kontrolluSebep, zaman);
    }

    // ---------------- Yazisma ve cozum ----------------

    public Mesaj VatandasMesajiEkle(Guid vatandasId, string metin, DateTimeOffset zaman)
    {
        SahibiMi(vatandasId);
        AcikOlmali();
        DurumDegil(SikayetDurumu.OtoCozumBekliyor, "Önce otomatik çözüm önerisine cevap verin (Çözdü / Çözmedi).");
        var mesaj = new Mesaj(Id, vatandasId, vatandastanMi: true, metin, nihaiCozumMu: false, zaman);
        _mesajlar.Add(mesaj);
        return mesaj;
    }

    public Mesaj CalisanMesajiEkle(Guid calisanId, string metin, DateTimeOffset zaman)
    {
        DurumGerekli(SikayetDurumu.Departmanda, "Sadece departmandaki açık bir şikayete mesaj yazılabilir.");
        var mesaj = new Mesaj(Id, calisanId, vatandastanMi: false, metin, nihaiCozumMu: false, zaman);
        _mesajlar.Add(mesaj);
        return mesaj;
    }

    // Calisan nihai cozumu yazar: sikayet kapanir, vatandasa mail gider (mail Application'da).
    public Mesaj NihaiCozumYaz(Guid calisanId, string metin, DateTimeOffset zaman)
    {
        DurumGerekli(SikayetDurumu.Departmanda, "Sadece departmandaki açık bir şikayet çözülebilir.");
        var mesaj = new Mesaj(Id, calisanId, vatandastanMi: false, metin, nihaiCozumMu: true, zaman);
        _mesajlar.Add(mesaj);
        Coz(Sikayetler.CozumSekli.NihaiCozum, zaman);
        HareketEkle(HareketTuru.Cozuldu, calisanId, DepartmanId, null, null, zaman);
        return mesaj;
    }

    // Ek sadece sikayet acikken ve en fazla 3 tane.
    public Ek EkEkle(string dosyaAdi, string icerikTuru, long boyut, string depoAnahtari)
    {
        AcikOlmali();
        if (_ekler.Count >= EnFazlaEkSayisi)
        {
            throw new DomainHatasi($"Bir şikayete en fazla {EnFazlaEkSayisi} dosya eklenebilir.");
        }
        var ek = new Ek(Id, dosyaAdi, icerikTuru, boyut, depoAnahtari);
        _ekler.Add(ek);
        return ek;
    }

    // Temizlik servisi: cozulmus ve 90 gunu gecmis sikayet (ekleriyle) silinebilir. Acik sikayet hic silinmez.
    public bool SilinebilirMi(DateTimeOffset simdi) =>
        Durum == SikayetDurumu.Cozuldu && CozumZamani is { } cozum && simdi - cozum >= SaklamaSuresi;

    // ---------------- Yardimcilar ----------------

    private void DepartmanaDusur() =>
        Durum = DepartmanId is null ? SikayetDurumu.Yonlendirilmemis : SikayetDurumu.Departmanda;

    private void Coz(CozumSekli sekil, DateTimeOffset zaman)
    {
        Durum = SikayetDurumu.Cozuldu;
        CozumSekli = sekil;
        CozumZamani = zaman;
    }

    private void HareketEkle(HareketTuru tur, Guid? kullaniciId, Guid? eskiDepartman, Guid? yeniDepartman, string? aciklama,
        DateTimeOffset zaman) =>
        _hareketler.Add(new SikayetHareketi(Id, tur, kullaniciId, eskiDepartman, yeniDepartman, aciklama, zaman));

    private void SahibiMi(Guid vatandasId)
    {
        if (vatandasId != VatandasId)
        {
            throw new DomainHatasi("Bu şikayet size ait değil.");
        }
    }

    private void AcikOlmali()
    {
        if (Durum == SikayetDurumu.Cozuldu)
        {
            throw new DomainHatasi("Bu şikayet çözüldü; artık değiştirilemez.");
        }
    }

    private void DurumGerekli(SikayetDurumu gerekli, string mesaj)
    {
        if (Durum != gerekli)
        {
            throw new DomainHatasi(mesaj);
        }
    }

    private void DurumDegil(SikayetDurumu yasak, string mesaj)
    {
        if (Durum == yasak)
        {
            throw new DomainHatasi(mesaj);
        }
    }
}
