namespace SikayetYonetimi.Desktop.Core.Gunluk;

// Log yazma sozlesmesi (uygulamasi masaustu projesinde SerilogGunlukcu). Sifre, anahtar ve sikayet metni loglanmaz.
public interface IGunlukcu
{
    void Bilgi(string mesaj);
    void Uyari(string mesaj);
    void Hata(Exception hata, string mesaj);
}
