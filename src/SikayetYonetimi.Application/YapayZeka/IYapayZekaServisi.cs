using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.YapayZeka;

// Yapay zeka saglayicisinin sozlesmesi. Uygulamalari Infrastructure'da (saglayici ayardan secilir, Ali karari 04.12);
// "saglayici yok" uygulamasi her cagrida YapayZekaKullanilamiyorHatasi firlatir. Stateless: her cagri bagimsiz.
// Gonderilen metin her zaman MASKELENMIS metindir (KVKK, Ali karari 04.12).
public interface IYapayZekaServisi
{
    // departmanlar: aktif departman adlari; yapay zeka bunlardan birini secer ya da hicbirini (null).
    Task<YapayZekaAnalizi> SikayetiAnalizEtAsync(string maskeliMetin, IReadOnlyList<string> departmanlar, CancellationToken iptal);

    // Calisanin taslak cevabini kurumsal dile cevirir (anlam degismez).
    Task<string> KurumsalDileCevirAsync(string maskeliMetin, CancellationToken iptal);
}

// OtoCozum bos degilse "kucuk sorun, vatandasa cozum onerilebilir".
public sealed record YapayZekaAnalizi(string DuzeltilmisMetin, Duygu Duygu, string? DepartmanAdi, string? OtoCozum);

// Saglayici ayarli degil, zaman asimi, kota, gecersiz cevap... Beklenen hata: sikayet yapay zekasiz alinir, hak dusmez.
public sealed class YapayZekaKullanilamiyorHatasi(string sebep, Exception? ic = null)
    : Exception($"Yapay zekâ şu anda kullanılamıyor: {sebep}", ic);
