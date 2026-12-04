using SikayetYonetimi.Domain.Ortak;

namespace SikayetYonetimi.Domain.YapayZeka;

// Bir vatandasin bir yapay zeka hakkini kullandigi an (sikayet analizi basina bir kayit).
// Kayan 24 saatlik kota bu kayitlardan sayilir; 24 saatten eskiler arka planda silinebilir.
public sealed class YapayZekaKullanimi : Varlik
{
    private YapayZekaKullanimi()
    {
    }

    public YapayZekaKullanimi(Guid kullaniciId, DateTimeOffset zaman)
    {
        KullaniciId = Kontrol.Kimlik(kullaniciId, "Kullanıcı");
        Zaman = zaman;
    }

    public Guid KullaniciId { get; private set; }
    public DateTimeOffset Zaman { get; private set; }
}
