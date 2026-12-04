using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text;
using SikayetYonetimi.Application.Bildirimler;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Kimlik;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Contracts.Kimlik;
using SikayetYonetimi.Domain.Departmanlar;
using SikayetYonetimi.Domain.Ortak;
using SikayetYonetimi.Infrastructure.Veritabani;

namespace SikayetYonetimi.Infrastructure.Kimlik;

// Hesap ve oturum islemleri (ASP.NET Core Identity). Guvenlik kurallari:
//  - "Hesap var mi?" yoklanamasin: kayit, dogrulama maili ve sifre sifirlama hesap olsun olmasin ayni cevabi verir;
//    girişte yanlis e-posta ile yanlis sifre ayni mesaji verir.
//  - Yanlis sifre: 5 denemede 15 dk kilit (Ali karari 04.12; Identity ayari BagimlilikKaydi'nda).
//  - Yenileme anahtari tek kullanimlik (rotasyon); iptal edilmis anahtar tekrar gelirse calinmis sayilir, kullanicinin
//    butun oturumlari kapatilir.
//  - Mail gonderilemezse islem geri alinmaz (hesap acildi); loglanir, kullanici maili tekrar isteyebilir.
internal sealed class KimlikServisi(
    UserManager<Kullanici> kullanicilar,
    UygulamaVeritabani vt,
    JwtUretici jwt,
    IMailServisi mail,
    IDepartmanDeposu departmanlar,
    ISaat saat,
    IOptions<JwtAyarlari> jwtAyarlari,
    IOptions<WebAyarlari> webAyarlari,
    ILogger<KimlikServisi> log) : IKimlikServisi
{
    private const string GirisHatasi = "E-posta ya da şifre hatalı.";
    private const string OturumHatasi = "Oturumunuzun süresi doldu; tekrar giriş yapın.";

    // ---------------- Vatandas hesabi ----------------

    public async Task VatandasKaydetAsync(string adSoyad, string eposta, string sifre, CancellationToken iptal)
    {
        if (await kullanicilar.FindByEmailAsync(eposta) is not null)
        {
            log.LogInformation("Kayit: e-posta zaten kayitli, ayni cevap donuldu.");
            return;
        }
        var kullanici = new Kullanici { UserName = eposta, Email = eposta, AdSoyad = adSoyad, KayitZamani = saat.Simdi };
        KimlikSonucunuKontrolEt(await kullanicilar.CreateAsync(kullanici, sifre), nameof(KayitIstegi.Sifre));
        KimlikSonucunuKontrolEt(await kullanicilar.AddToRoleAsync(kullanici, Roller.Vatandas), "");
        await DogrulamaMailiGonderAsync(kullanici, iptal);
    }

    public async Task EpostaDogrulaAsync(Guid kullaniciId, string kod, CancellationToken iptal)
    {
        Kullanici kullanici = await kullanicilar.FindByIdAsync(kullaniciId.ToString())
            ?? throw new DomainHatasi("Doğrulama bağlantısı geçersiz ya da süresi dolmuş.");
        if (kullanici.EmailConfirmed)
        {
            return;
        }
        IdentityResult sonuc = await kullanicilar.ConfirmEmailAsync(kullanici, KodCoz(kod));
        if (!sonuc.Succeeded)
        {
            throw new DomainHatasi("Doğrulama bağlantısı geçersiz ya da süresi dolmuş. Yeni bağlantı isteyebilirsiniz.");
        }
    }

    public async Task DogrulamaMailiniTekrarGonderAsync(string eposta, CancellationToken iptal)
    {
        Kullanici? kullanici = await kullanicilar.FindByEmailAsync(eposta);
        if (kullanici is { EmailConfirmed: false } && await kullanicilar.IsInRoleAsync(kullanici, Roller.Vatandas))
        {
            await DogrulamaMailiGonderAsync(kullanici, iptal);
        }
    }

    // ---------------- Oturum ----------------

    public async Task<OturumDto> GirisYapAsync(string eposta, string sifre, CancellationToken iptal)
    {
        Kullanici kullanici = await kullanicilar.FindByEmailAsync(eposta) ?? throw new KimlikDogrulamaHatasi(GirisHatasi);
        if (await kullanicilar.IsLockedOutAsync(kullanici))
        {
            throw new KimlikDogrulamaHatasi("Çok sayıda hatalı deneme yüzünden hesabınız 15 dakika kilitlendi.");
        }
        if (!await kullanicilar.CheckPasswordAsync(kullanici, sifre))
        {
            await kullanicilar.AccessFailedAsync(kullanici);
            throw new KimlikDogrulamaHatasi(await kullanicilar.IsLockedOutAsync(kullanici)
                ? "Çok sayıda hatalı deneme yüzünden hesabınız 15 dakika kilitlendi."
                : GirisHatasi);
        }
        await kullanicilar.ResetAccessFailedCountAsync(kullanici);

        // Bu kontroller sifre dogrulandiktan SONRA: hesabin durumu sadece sifreyi bilene soylenir.
        if (!kullanici.Aktif)
        {
            throw new KimlikDogrulamaHatasi("Hesabınız pasif; yöneticinize başvurun.");
        }
        if (!kullanici.EmailConfirmed)
        {
            throw new KimlikDogrulamaHatasi("Önce e-posta adresinizi doğrulayın (gelen kutunuza bağlantı gönderdik).");
        }
        return await OturumAcAsync(kullanici, iptal);
    }

    public async Task<OturumDto> OturumYenileAsync(string yenilemeAnahtari, CancellationToken iptal)
    {
        DateTimeOffset simdi = saat.Simdi;
        string ozet = JwtUretici.Ozetle(yenilemeAnahtari);
        YenilemeAnahtari kayit = await vt.YenilemeAnahtarlari.FirstOrDefaultAsync(y => y.Ozet == ozet, iptal)
            ?? throw new KimlikDogrulamaHatasi(OturumHatasi);

        if (kayit.YerineGecenId is not null)
        {
            // Yenilemede kullanilip yerine yenisi verilmis anahtar tekrar geldi: anahtar calinmis olabilir, butun
            // oturumlar kapatilir. (Cikis, sifre degisikligi ya da pasiflestirme ile iptal edilenler buraya girmez.)
            log.LogWarning("Iptal edilmis yenileme anahtari tekrar kullanildi; kullanicinin butun oturumlari kapatiliyor. Kullanici {KullaniciId}",
                kayit.KullaniciId);
            await ButunOturumlariKapatAsync(kayit.KullaniciId, iptal);
            throw new KimlikDogrulamaHatasi(OturumHatasi);
        }
        if (!kayit.GecerliMi(simdi))
        {
            throw new KimlikDogrulamaHatasi(OturumHatasi);
        }
        Kullanici? kullanici = await kullanicilar.FindByIdAsync(kayit.KullaniciId.ToString());
        if (kullanici is not { Aktif: true })
        {
            await ButunOturumlariKapatAsync(kayit.KullaniciId, iptal);
            throw new KimlikDogrulamaHatasi("Hesabınız pasif; yöneticinize başvurun.");
        }

        OturumDto oturum = await OturumAcAsync(kullanici, iptal, eski: kayit);
        return oturum;
    }

    public async Task CikisYapAsync(string yenilemeAnahtari, CancellationToken iptal)
    {
        string ozet = JwtUretici.Ozetle(yenilemeAnahtari);
        YenilemeAnahtari? kayit = await vt.YenilemeAnahtarlari.FirstOrDefaultAsync(y => y.Ozet == ozet, iptal);
        if (kayit is { IptalZamani: null })
        {
            kayit.IptalZamani = saat.Simdi;
            await vt.SaveChangesAsync(iptal);
        }
    }

    // ---------------- Sifre ----------------

    public async Task SifreSifirlamaIsteAsync(string eposta, CancellationToken iptal)
    {
        Kullanici? kullanici = await kullanicilar.FindByEmailAsync(eposta);
        if (kullanici is not { Aktif: true })
        {
            return;
        }
        string baglanti = await SifreBaglantisiAsync(kullanici);
        await MailGonderAsync(() => mail.SifreSifirlamaGonderAsync(kullanici.Email!, kullanici.AdSoyad, baglanti, iptal), "sifre sifirlama");
    }

    public async Task SifreBelirleAsync(Guid kullaniciId, string kod, string yeniSifre, CancellationToken iptal)
    {
        Kullanici kullanici = await kullanicilar.FindByIdAsync(kullaniciId.ToString())
            ?? throw new DomainHatasi("Bağlantı geçersiz ya da süresi dolmuş.");
        IdentityResult sonuc = await kullanicilar.ResetPasswordAsync(kullanici, KodCoz(kod), yeniSifre);
        if (sonuc.Errors.Any(h => h.Code == nameof(IdentityErrorDescriber.InvalidToken)))
        {
            throw new DomainHatasi("Bağlantı geçersiz ya da süresi dolmuş. Yeniden 'Şifremi unuttum' ile isteyebilirsiniz.");
        }
        KimlikSonucunuKontrolEt(sonuc, nameof(SifreBelirleIstegi.YeniSifre));

        // Maildeki baglantiyi kullanabildi: e-posta adresi de dogrulanmis olur (calisanin ilk sifresi bu yoldan).
        kullanici.EmailConfirmed = true;
        await kullanicilar.UpdateAsync(kullanici);
        await kullanicilar.ResetAccessFailedCountAsync(kullanici);
        await kullanicilar.SetLockoutEndDateAsync(kullanici, null);
        await ButunOturumlariKapatAsync(kullanici.Id, iptal);   // eski sifreyle acilmis oturumlar kapanir
    }

    // ---------------- Calisanlar (admin) ----------------

    public async Task<CalisanDto> CalisanOlusturAsync(string adSoyad, string eposta, Guid departmanId, CancellationToken iptal)
    {
        Departman departman = await AktifDepartmanAsync(departmanId, iptal);
        if (await kullanicilar.FindByEmailAsync(eposta) is not null)
        {
            throw new DomainHatasi("Bu e-posta ile kayıtlı bir hesap var.");
        }
        var calisan = new Kullanici
        {
            UserName = eposta, Email = eposta, AdSoyad = adSoyad, DepartmanId = departman.Id, KayitZamani = saat.Simdi
        };
        KimlikSonucunuKontrolEt(await kullanicilar.CreateAsync(calisan), nameof(CalisanOlusturIstegi.Eposta));   // sifresiz
        KimlikSonucunuKontrolEt(await kullanicilar.AddToRoleAsync(calisan, Roller.Calisan), "");

        string baglanti = await SifreBaglantisiAsync(calisan);
        await MailGonderAsync(() => mail.SifreBelirlemeGonderAsync(eposta, adSoyad, baglanti, iptal), "calisan sifre belirleme");
        return CalisanDto(calisan, departman.Ad);
    }

    public async Task<IReadOnlyList<CalisanDto>> CalisanlariListeleAsync(CancellationToken iptal)
    {
        IList<Kullanici> calisanlar = await kullanicilar.GetUsersInRoleAsync(Roller.Calisan);
        Dictionary<Guid, string> adlar = (await departmanlar.ListeleAsync(sadeceAktif: false, iptal)).ToDictionary(d => d.Id, d => d.Ad);
        return [.. calisanlar.OrderBy(c => c.AdSoyad)
            .Select(c => CalisanDto(c, c.DepartmanId is { } d ? adlar.GetValueOrDefault(d) : null))];
    }

    public async Task<CalisanDto> CalisanGuncelleAsync(Guid calisanId, Guid departmanId, bool aktif, CancellationToken iptal)
    {
        Kullanici calisan = await kullanicilar.FindByIdAsync(calisanId.ToString()) ?? throw new BulunamadiHatasi("Çalışan bulunamadı.");
        if (!await kullanicilar.IsInRoleAsync(calisan, Roller.Calisan))
        {
            throw new BulunamadiHatasi("Çalışan bulunamadı.");
        }
        Departman departman = calisan.DepartmanId == departmanId
            ? await departmanlar.GetirAsync(departmanId, iptal) ?? throw new BulunamadiHatasi("Departman bulunamadı.")
            : await AktifDepartmanAsync(departmanId, iptal);
        bool oturumlarKapansin = calisan.Aktif && !aktif || calisan.DepartmanId != departmanId;
        calisan.DepartmanId = departman.Id;
        calisan.Aktif = aktif;
        KimlikSonucunuKontrolEt(await kullanicilar.UpdateAsync(calisan), "");
        if (oturumlarKapansin)
        {
            // Departmani degisen calisanin JWT'sindeki departman eskidi; pasif calisan hic giremesin.
            // (Elindeki erisim anahtari en fazla 15 dk daha gecerlidir; sonra yenileyemez.)
            await ButunOturumlariKapatAsync(calisan.Id, iptal);
        }
        return CalisanDto(calisan, departman.Ad);
    }

    public async Task<KullaniciDto> KullaniciGetirAsync(Guid kullaniciId, CancellationToken iptal)
    {
        Kullanici kullanici = await kullanicilar.FindByIdAsync(kullaniciId.ToString()) ?? throw new BulunamadiHatasi("Kullanıcı bulunamadı.");
        return await KullaniciDtoAsync(kullanici, iptal);
    }

    // ---------------- Yardimcilar ----------------

    private async Task<OturumDto> OturumAcAsync(Kullanici kullanici, CancellationToken iptal, YenilemeAnahtari? eski = null)
    {
        DateTimeOffset simdi = saat.Simdi;
        KullaniciDto bilgi = await KullaniciDtoAsync(kullanici, iptal);
        (string erisim, DateTimeOffset erisimBitisi) = jwt.ErisimAnahtariUret(kullanici, bilgi.Rol, simdi);
        (string yenileme, string ozet) = JwtUretici.YenilemeAnahtariUret();
        var kayit = new YenilemeAnahtari
        {
            KullaniciId = kullanici.Id,
            Ozet = ozet,
            OlusturmaZamani = simdi,
            SonKullanma = simdi.AddDays(jwtAyarlari.Value.YenilemeSuresiGun)
        };
        vt.YenilemeAnahtarlari.Add(kayit);
        if (eski is not null)
        {
            eski.IptalZamani = simdi;
            eski.YerineGecenId = kayit.Id;
        }
        await vt.SaveChangesAsync(iptal);
        return new OturumDto(erisim, erisimBitisi, yenileme, kayit.SonKullanma, bilgi);
    }

    private async Task ButunOturumlariKapatAsync(Guid kullaniciId, CancellationToken iptal)
    {
        DateTimeOffset simdi = saat.Simdi;
        await vt.YenilemeAnahtarlari
            .Where(y => y.KullaniciId == kullaniciId && y.IptalZamani == null)
            .ExecuteUpdateAsync(a => a.SetProperty(y => y.IptalZamani, simdi), iptal);
    }

    private async Task<KullaniciDto> KullaniciDtoAsync(Kullanici kullanici, CancellationToken iptal)
    {
        string rol = (await kullanicilar.GetRolesAsync(kullanici)).FirstOrDefault()
            ?? throw new InvalidOperationException($"Kullanicinin rolu yok: {kullanici.Id}");   // bug: her hesap rolle acilir
        string? departmanAdi = kullanici.DepartmanId is { } d ? (await departmanlar.GetirAsync(d, iptal))?.Ad : null;
        return new KullaniciDto(kullanici.Id, kullanici.AdSoyad, kullanici.Email ?? "", rol, kullanici.DepartmanId, departmanAdi);
    }

    private static CalisanDto CalisanDto(Kullanici c, string? departmanAdi) =>
        new(c.Id, c.AdSoyad, c.Email ?? "", c.DepartmanId, departmanAdi, c.Aktif, c.PasswordHash is not null);

    private async Task<Departman> AktifDepartmanAsync(Guid id, CancellationToken iptal)
    {
        Departman departman = await departmanlar.GetirAsync(id, iptal) ?? throw new BulunamadiHatasi("Departman bulunamadı.");
        return departman.Aktif ? departman : throw new DomainHatasi($"'{departman.Ad}' departmanı pasif.");
    }

    private async Task DogrulamaMailiGonderAsync(Kullanici kullanici, CancellationToken iptal)
    {
        string kod = KodKodla(await kullanicilar.GenerateEmailConfirmationTokenAsync(kullanici));
        string baglanti = $"{WebAdresi}/eposta-dogrula?kullanici={kullanici.Id}&kod={kod}";
        await MailGonderAsync(() => mail.EpostaDogrulamaGonderAsync(kullanici.Email!, kullanici.AdSoyad, baglanti, iptal), "e-posta dogrulama");
    }

    private async Task<string> SifreBaglantisiAsync(Kullanici kullanici)
    {
        string kod = KodKodla(await kullanicilar.GeneratePasswordResetTokenAsync(kullanici));
        return $"{WebAdresi}/sifre-belirle?kullanici={kullanici.Id}&kod={kod}";
    }

    private string WebAdresi => webAyarlari.Value.AdresTabani.TrimEnd('/');

    private async Task MailGonderAsync(Func<Task> gonder, string tur)
    {
        try
        {
            await gonder();
        }
        catch (MailGonderilemediHatasi hata)
        {
            log.LogError(hata, "Hesap maili gonderilemedi ({Tur}).", tur);
        }
    }

    // Identity'nin kodu URL'de bozulmasin: Base64Url.
    private static string KodKodla(string kod) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(kod));

    private static string KodCoz(string kod)
    {
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(kod));
        }
        catch (FormatException)
        {
            throw new DomainHatasi("Bağlantı geçersiz ya da süresi dolmuş.");
        }
    }

    // Identity'nin dogrulama hatalari (sifre kurali, gecersiz e-posta) alan alan DogrulamaHatasi olur; e-posta cakismasi
    // DomainHatasi. Baska bir hata (beklenmeyen) bug sayilir.
    private static void KimlikSonucunuKontrolEt(IdentityResult sonuc, string alan)
    {
        if (sonuc.Succeeded)
        {
            return;
        }
        if (sonuc.Errors.Any(h => h.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            throw new DomainHatasi("Bu e-posta ile kayıtlı bir hesap var.");
        }
        if (sonuc.Errors.All(h => h.Code.StartsWith("Password", StringComparison.Ordinal) || h.Code == nameof(IdentityErrorDescriber.InvalidEmail)))
        {
            throw new DogrulamaHatasi(new Dictionary<string, string[]> { [alan] = [.. sonuc.Errors.Select(h => h.Description)] });
        }
        throw new InvalidOperationException("Identity islemi basarisiz: " + string.Join(", ", sonuc.Errors.Select(h => h.Code)));
    }
}
