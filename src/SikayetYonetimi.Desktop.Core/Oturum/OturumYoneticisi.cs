using SikayetYonetimi.Contracts.Kimlik;
using SikayetYonetimi.Desktop.Core.Api;
using SikayetYonetimi.Desktop.Core.Gunluk;

namespace SikayetYonetimi.Desktop.Core.Oturum;

// Giris, "Beni hatirla" ile otomatik giris ve cikis. Masaustu calisan ve admin icindir; vatandas girerse oturum hemen
// kapatilir (web sitesine yonlendirilir).
public sealed class OturumYoneticisi
{
    private readonly ApiIstemcisi _api;
    private readonly IOturumKasasi _kasa;
    private readonly AyarDeposu _ayarlar;
    private readonly IGunlukcu _gunluk;
    private bool _beniHatirla;

    public OturumYoneticisi(ApiIstemcisi api, IOturumKasasi kasa, AyarDeposu ayarlar, IGunlukcu gunluk)
    {
        _api = api;
        _kasa = kasa;
        _ayarlar = ayarlar;
        _gunluk = gunluk;
        // Sunucu her yenilemede yeni anahtar verir; eskisi gecersizdir. Hatirlaniyorsa diskteki de guncellenmeli,
        // yoksa bir sonraki acilista kayitli anahtar "kullanilmis" sayilip butun oturumlar kapanir.
        _api.OturumYenilendi += oturum =>
        {
            if (_beniHatirla && _api.SunucuAdresi is { } adres && oturum.YenilemeAnahtari is { } anahtar)
            {
                _kasa.Kaydet(new KayitliOturum(adres.ToString(), anahtar));
            }
        };
    }

    public KullaniciDto? Kullanici { get; private set; }
    public bool AdminMi => Kullanici?.Rol == "Admin";

    public async Task<KullaniciDto> GirisYapAsync(string sunucuAdresi, string eposta, string sifre, bool beniHatirla,
        CancellationToken iptal = default)
    {
        _api.SunucuyuAyarla(AdresCoz(sunucuAdresi));
        OturumDto oturum = await _api.GirisYapAsync(eposta, sifre, iptal);
        await RolKontroluAsync(oturum);

        _beniHatirla = beniHatirla;
        _ayarlar.Kaydet(new AyarDeposu.Ayarlar(_api.SunucuAdresi!.ToString(), eposta));
        if (beniHatirla)
        {
            _kasa.Kaydet(new KayitliOturum(_api.SunucuAdresi.ToString(), oturum.YenilemeAnahtari!));
        }
        else
        {
            _kasa.Sil();
        }
        Kullanici = oturum.Kullanici;
        _gunluk.Bilgi($"Giris yapildi (rol: {oturum.Kullanici.Rol}).");
        return oturum.Kullanici;
    }

    // Acilista: kayitli oturum varsa sifresiz giris. Anahtar gecersizse kayit silinir (giris ekrani acilir).
    // Sunucuya ulasilamazsa kayit SILINMEZ (sunucu sonra acilinca yine calissin); hata cagirana gider.
    public async Task<KullaniciDto?> KayitliOturumlaGirAsync(CancellationToken iptal = default)
    {
        if (_kasa.Oku() is not { } kayitli)
        {
            return null;
        }
        try
        {
            _api.SunucuyuAyarla(new Uri(kayitli.SunucuAdresi));
            OturumDto oturum = await _api.KayitliOturumlaGirAsync(kayitli.YenilemeAnahtari, iptal);
            await RolKontroluAsync(oturum);
            _beniHatirla = true;
            _kasa.Kaydet(kayitli with { YenilemeAnahtari = oturum.YenilemeAnahtari! });
            Kullanici = oturum.Kullanici;
            _gunluk.Bilgi("Kayitli oturumla giris yapildi.");
            return oturum.Kullanici;
        }
        catch (ApiHatasi hata) when (hata.Durum is 401 or 403)
        {
            _kasa.Sil();
            _gunluk.Bilgi("Kayitli oturum gecersiz; giris ekrani aciliyor.");
            return null;
        }
        catch (UriFormatException)
        {
            _kasa.Sil();
            return null;
        }
    }

    public async Task CikisYapAsync()
    {
        _kasa.Sil();
        _beniHatirla = false;
        Kullanici = null;
        await _api.CikisYapAsync();
        _gunluk.Bilgi("Cikis yapildi.");
    }

    // Kullanici "sunucu:7180" ya da "https://sunucu" yazabilir; sema yoksa https varsayilir.
    public static Uri AdresCoz(string metin)
    {
        string temiz = metin.Trim();
        if (!temiz.Contains("://", StringComparison.Ordinal))
        {
            temiz = "https://" + temiz;
        }
        if (!Uri.TryCreate(temiz, UriKind.Absolute, out Uri? adres)
            || (adres.Scheme != Uri.UriSchemeHttps && adres.Scheme != Uri.UriSchemeHttp) || string.IsNullOrEmpty(adres.Host))
        {
            throw new ApiHatasi(0, "Sunucu adresi geçersiz. Örnek: https://sunucu.ornek.com", new Dictionary<string, string[]>());
        }
        // Sifre ve anahtar duz metin gitmesin: http sadece bu bilgisayardaki gelistirme sunucusuna.
        if (adres.Scheme == Uri.UriSchemeHttp && !adres.IsLoopback)
        {
            throw new ApiHatasi(0, "Güvenlik için sunucu adresi https:// ile başlamalı.", new Dictionary<string, string[]>());
        }
        return adres;
    }

    private async Task RolKontroluAsync(OturumDto oturum)
    {
        if (oturum.Kullanici.Rol is "Calisan" or "Admin")
        {
            return;
        }
        await _api.CikisYapAsync();
        throw new ApiHatasi(403, "Masaüstü uygulaması çalışan ve yöneticiler içindir. Vatandaşlar web sitesini kullanır.",
            new Dictionary<string, string[]>());
    }
}
