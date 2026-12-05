using MediatR;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Dosyalar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Domain.Ortak;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

// Akis: icerik bellege en fazla 5 MB + 1 bayt okunur (fazlasi okunmadan reddedilir) -> dosya imzasindan gercek tur ->
// once Domain kurallari (acik mi, 3'u gecti mi) -> depoya yazilir -> kayit. Kayit basarisiz olursa depoya yazilan
// dosya silinir (sahipsiz dosya kalmasin).
internal sealed class EkYukleIsleyici(
    IKullaniciBaglami kullanici,
    ISikayetDeposu sikayetler,
    IDosyaDeposu dosyalar,
    IIslemBirimi islemBirimi) : IRequestHandler<EkYukleKomutu, EkDto>
{
    public async Task<EkDto> Handle(EkYukleKomutu komut, CancellationToken iptal)
    {
        Yetki.RolOlmali(kullanici, KullaniciRolu.Vatandas);
        Sikayet sikayet = await sikayetler.GetirAsync(komut.SikayetId, kullanici, iptal);

        using var bellek = new MemoryStream();
        await KopyalaSinirliAsync(komut.Icerik, bellek, Ek.EnFazlaBoyut + 1, iptal);
        if (bellek.Length > Ek.EnFazlaBoyut)
        {
            throw new DomainHatasi("Dosya boyutu en fazla 5 MB olabilir.");
        }
        string icerikTuru = DosyaImzasi.IcerikTurunuBul(bellek.GetBuffer().AsSpan(0, (int)Math.Min(bellek.Length, DosyaImzasi.GerekenBayt)))
            ?? throw new DomainHatasi("Sadece resim (JPEG, PNG, WebP) ve PDF dosyası eklenebilir.");

        bellek.Position = 0;
        string anahtar = await dosyalar.KaydetAsync(bellek, iptal);
        try
        {
            Ek ek = sikayet.EkEkle(komut.DosyaAdi, icerikTuru, bellek.Length, anahtar);
            await islemBirimi.KaydetAsync(iptal);
            return SikayetDonusturucu.Ek(ek);
        }
        catch
        {
            await dosyalar.SilAsync(anahtar, CancellationToken.None);
            throw;
        }
    }

    private static async Task KopyalaSinirliAsync(Stream kaynak, Stream hedef, long enFazla, CancellationToken iptal)
    {
        byte[] tampon = new byte[81920];
        long toplam = 0;
        int okunan;
        while (toplam < enFazla && (okunan = await kaynak.ReadAsync(tampon.AsMemory(0, (int)Math.Min(tampon.Length, enFazla - toplam)), iptal)) > 0)
        {
            await hedef.WriteAsync(tampon.AsMemory(0, okunan), iptal);
            toplam += okunan;
        }
    }
}
