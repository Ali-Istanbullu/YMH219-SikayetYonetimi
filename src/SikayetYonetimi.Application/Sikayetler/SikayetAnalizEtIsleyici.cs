using MediatR;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Maskeleme;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Application.YapayZeka;
using SikayetYonetimi.Contracts.YapayZeka;
using SikayetYonetimi.Domain.Departmanlar;
using SikayetYonetimi.Domain.Sikayetler;
using SikayetYonetimi.Domain.YapayZeka;

namespace SikayetYonetimi.Application.Sikayetler;

// 1) Kota (kayan 24 saatte 3): dolduysa KotaDolduHatasi (-> 429), vatandas yapay zekasiz gonderebilir.
// 2) Kisisel veriler maskelenir, yapay zekaya sadece maskeli metin gider.
// 3) Yapay zeka calismazsa YapayZekaKullanilamiyorHatasi (-> 503): hak DUSMEZ.
// 4) Basariliysa: yer tutucular geri acilir, departman adi aktif departmanlardan birine eslenir, hak duser.
internal sealed class SikayetAnalizEtIsleyici(
    IKullaniciBaglami kullanici,
    IYapayZekaServisi yapayZeka,
    KisiselVeriMaskeleyici maskeleyici,
    IDepartmanDeposu departmanlar,
    IYapayZekaKullanimDeposu kullanimlar,
    IIslemBirimi islemBirimi,
    ISaat saat) : IRequestHandler<SikayetAnalizEtKomutu, AnalizSonucuDto>
{
    public async Task<AnalizSonucuDto> Handle(SikayetAnalizEtKomutu komut, CancellationToken iptal)
    {
        Yetki.RolOlmali(kullanici, KullaniciRolu.Vatandas);
        DateTimeOffset simdi = saat.Simdi;

        IReadOnlyList<DateTimeOffset> zamanlar =
            await kullanimlar.ZamanlariGetirAsync(kullanici.KullaniciId, simdi - YapayZekaKotasi.Pencere, iptal);
        int kalan = YapayZekaKotasi.KalanHak(zamanlar, simdi);
        if (kalan == 0)
        {
            throw new KotaDolduHatasi(YapayZekaKotasi.YenilenmeZamani(zamanlar, simdi));
        }

        IReadOnlyList<Departman> aktifler = await departmanlar.ListeleAsync(sadeceAktif: true, iptal);
        MaskeliMetin maskeli = maskeleyici.Maskele(komut.Metin.Trim());
        YapayZekaAnalizi analiz = await yapayZeka.SikayetiAnalizEtAsync(maskeli.Metin, [.. aktifler.Select(d => d.Ad)], iptal);

        Departman? departman = aktifler.FirstOrDefault(d =>
            string.Equals(d.Ad, analiz.DepartmanAdi?.Trim(), StringComparison.CurrentCultureIgnoreCase));
        string? otoCozum = string.IsNullOrWhiteSpace(analiz.OtoCozum) ? null : maskeli.GeriAc(analiz.OtoCozum);
        var sonuc = new YapayZekaSonucu(analiz.Duygu, departman?.Id, otoCozum);
        string duzeltilmis = string.IsNullOrWhiteSpace(analiz.DuzeltilmisMetin)
            ? komut.Metin.Trim()
            : maskeli.GeriAc(analiz.DuzeltilmisMetin.Trim());

        var kullanim = new YapayZekaKullanimi(kullanici.KullaniciId, komut.Metin, duzeltilmis, sonuc, simdi);
        kullanimlar.Ekle(kullanim);
        await islemBirimi.KaydetAsync(iptal);

        return new AnalizSonucuDto(kullanim.Id, kullanim.DuzeltilmisMetin, sonuc.Oncelik.ToString(), departman?.Ad,
            kullanim.OtoCozum, kalan - 1);
    }
}
