using SikayetYonetimi.Domain.Ortak;

namespace SikayetYonetimi.Domain.Departmanlar;

// Sikayetlerin yonlendirildigi birim (Teknik Destek, Faturalandirma ...). Admin ekler, adini degistirir, pasif yapar.
// Pasif departmana yeni sikayet yonlendirilmez ve aktarilmaz; eski sikayetleri ve calisanlari kaybolmaz
// (silmek yerine pasif: gecmis kayitlar bozulmasin).
public sealed class Departman : Varlik
{
    public const int AdEnFazla = 100;

    private Departman(string ad)
    {
        Ad = ad;
        Aktif = true;
    }

    public string Ad { get; private set; }
    public bool Aktif { get; private set; }

    public static Departman Olustur(string ad) => new(Kontrol.Metin(ad, "Departman adı", AdEnFazla));

    public void AdiDegistir(string yeniAd) => Ad = Kontrol.Metin(yeniAd, "Departman adı", AdEnFazla);

    public void Pasiflestir() => Aktif = false;

    public void Aktiflestir() => Aktif = true;
}
