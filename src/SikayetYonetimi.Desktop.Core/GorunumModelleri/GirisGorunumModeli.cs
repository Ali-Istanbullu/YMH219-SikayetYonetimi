using SikayetYonetimi.Desktop.Core.Oturum;

namespace SikayetYonetimi.Desktop.Core.GorunumModelleri;

// Giris ekrani. Sunucu adresi ve e-posta son girisden hatirlanir (sifre hatirlanmaz; "Beni hatirla" anahtarla calisir).
public sealed class GirisGorunumModeli : GorunumModeli
{
    public const string VarsayilanSunucu = "https://localhost:7180";

    private readonly OturumYoneticisi _oturum;
    private string _sunucuAdresi;
    private string _eposta;
    private string _sifre = "";
    private bool _beniHatirla;

    public GirisGorunumModeli(OturumYoneticisi oturum, AyarDeposu ayarlar)
    {
        _oturum = oturum;
        AyarDeposu.Ayarlar kayitli = ayarlar.Oku();
        _sunucuAdresi = kayitli.SunucuAdresi?.TrimEnd('/') ?? VarsayilanSunucu;
        _eposta = kayitli.Eposta ?? "";
    }

    public string SunucuAdresi { get => _sunucuAdresi; set => Ayarla(ref _sunucuAdresi, value); }
    public string Eposta { get => _eposta; set => Ayarla(ref _eposta, value); }
    public string Sifre { get => _sifre; set => Ayarla(ref _sifre, value); }
    public bool BeniHatirla { get => _beniHatirla; set => Ayarla(ref _beniHatirla, value); }

    public async Task<bool> GirisYapAsync()
    {
        if (string.IsNullOrWhiteSpace(SunucuAdresi) || string.IsNullOrWhiteSpace(Eposta) || string.IsNullOrEmpty(Sifre))
        {
            Hata = "Sunucu adresi, e-posta ve şifre boş olamaz.";
            return false;
        }
        bool tamam = await CalistirAsync(() => _oturum.GirisYapAsync(SunucuAdresi, Eposta.Trim(), Sifre, BeniHatirla));
        Sifre = "";   // basarili da olsa basarisiz da olsa bellekte/ekranda kalmasin
        return tamam;
    }
}
