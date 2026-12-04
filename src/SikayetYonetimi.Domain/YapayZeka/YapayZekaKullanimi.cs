using SikayetYonetimi.Domain.Ortak;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Domain.YapayZeka;

// Bir vatandasin bir yapay zeka hakkini kullandigi sikayet analizi. Iki isi var:
//  1) Kayan 24 saatlik kota bu kayitlardan sayilir (YapayZekaKotasi).
//  2) Analizin sonucu sunucuda saklanir; vatandas sikayeti olustururken sadece bu kaydin kimligini gonderir.
//     Boylece istemci "yapay zeka kizgin degil dedi / su departmani secti" diye sonucu degistiremez.
// Bir analiz tek bir sikayette, en gec 1 saat icinde kullanilabilir.
public sealed class YapayZekaKullanimi : Varlik
{
    public static readonly TimeSpan GecerlilikSuresi = TimeSpan.FromHours(1);

    private YapayZekaKullanimi()
    {
        OrijinalMetin = "";
        DuzeltilmisMetin = "";
    }

    public YapayZekaKullanimi(Guid kullaniciId, string orijinalMetin, string duzeltilmisMetin, YapayZekaSonucu sonuc,
        DateTimeOffset zaman)
    {
        KullaniciId = Kontrol.Kimlik(kullaniciId, "Kullanıcı");
        OrijinalMetin = Kontrol.Metin(orijinalMetin, "Şikayet metni", Sikayet.MetinEnFazla);
        DuzeltilmisMetin = Kontrol.Metin(duzeltilmisMetin, "Düzeltilmiş metin", Sikayet.MetinEnFazla);
        Duygu = sonuc.Duygu;
        OnerilenDepartmanId = sonuc.OnerilenDepartmanId;
        OtoCozum = string.IsNullOrWhiteSpace(sonuc.OtoCozum) ? null : sonuc.OtoCozum.Trim();
        Zaman = zaman;
    }

    public Guid KullaniciId { get; private set; }
    public string OrijinalMetin { get; private set; }
    public string DuzeltilmisMetin { get; private set; }
    public Duygu Duygu { get; private set; }
    public Guid? OnerilenDepartmanId { get; private set; }
    public string? OtoCozum { get; private set; }
    public DateTimeOffset Zaman { get; private set; }
    public Guid? SikayetId { get; private set; }

    public YapayZekaSonucu Sonuc => new(Duygu, OnerilenDepartmanId, OtoCozum);

    // Sikayet olusturulurken: analiz bu vatandasin mi, kullanilmamis mi, suresi dolmamis mi?
    public void SikayeteBagla(Guid kullaniciId, Guid sikayetId, DateTimeOffset simdi)
    {
        if (kullaniciId != KullaniciId)
        {
            throw new DomainHatasi("Bu analiz size ait değil.");
        }
        if (SikayetId is not null)
        {
            throw new DomainHatasi("Bu analiz zaten bir şikayette kullanıldı.");
        }
        if (simdi - Zaman > GecerlilikSuresi)
        {
            throw new DomainHatasi("Analizin süresi doldu (1 saat). Şikayeti analiz etmeden gönderebilir ya da yeni analiz isteyebilirsiniz.");
        }
        SikayetId = Kontrol.Kimlik(sikayetId, "Şikayet");
    }
}
