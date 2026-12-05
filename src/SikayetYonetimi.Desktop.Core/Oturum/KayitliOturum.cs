namespace SikayetYonetimi.Desktop.Core.Oturum;

// "Beni hatirla": bir sonraki acilista sifresiz giris icin saklanan bilgi. Yenileme anahtari SIRDIR: diske sadece
// sifreli yazilir (Windows DPAPI, sadece bu Windows kullanicisi acabilir; uygulamasi masaustu projesinde).
public sealed record KayitliOturum(string SunucuAdresi, string YenilemeAnahtari);

public interface IOturumKasasi
{
    KayitliOturum? Oku();
    void Kaydet(KayitliOturum oturum);
    void Sil();
}
