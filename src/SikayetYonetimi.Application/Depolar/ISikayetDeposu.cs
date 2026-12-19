using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Depolar;

// Sikayetlerin kaliciligi (repository). Uygulamasi Infrastructure'da (EF Core + PostgreSQL); testlerde elle sahte.
// Degisiklikler IIslemBirimi.KaydetAsync ile kaydedilir.
public interface ISikayetDeposu
{
    // Mesaj, ek ve hareketleriyle birlikte (yoksa null).
    Task<Sikayet?> GetirAsync(Guid id, CancellationToken iptal);

    void Ekle(Sikayet sikayet);

    void Sil(Sikayet sikayet);

    // Filtreli, sayfali ozet liste (en yeni ustte). Bos filtre = hepsi.
    Task<SayfaDto<SikayetOzetiDto>> ListeleAsync(SikayetFiltresi filtre, int sayfa, int sayfaBoyutu, CancellationToken iptal);

    // Arka plan servisleri icin: oto-cozum cevabi bekleyen ve belirtilen andan once olusturulmus sikayetler.
    Task<IReadOnlyList<Sikayet>> OtoCozumZamaniDolanlariGetirAsync(DateTimeOffset oncesi, int enFazla, CancellationToken iptal);

    // Cozulmus ve cozum zamani belirtilen andan once olan sikayetler (ekleriyle).
    Task<IReadOnlyList<Sikayet>> SilinecekleriGetirAsync(DateTimeOffset cozumOncesi, int enFazla, CancellationToken iptal);

    // Admin istatistigi icin ham sayimlar (veritabaninda gruplanir).
    Task<IReadOnlyList<SikayetSayimi>> SayimlariGetirAsync(CancellationToken iptal);

    // PDF rapor icin: [baslangic, bitis) araliginda olusturulan sikayetlerin ozet alanlari (metin/mesaj/ek yok).
    Task<IReadOnlyList<RaporKaydi>> RaporKayitlariniGetirAsync(DateTimeOffset baslangic, DateTimeOffset bitis, CancellationToken iptal);
}

// OncelikOnce: yuksek oncelikli sikayetler once (calisan ve admin kuyrugu; Ali karari 05.12). Yoksa sadece yeniden eskiye.
public sealed record SikayetFiltresi(Guid? VatandasId = null, Guid? DepartmanId = null, SikayetDurumu? Durum = null,
    bool SadeceAcik = false, bool OncelikOnce = false);

// Departman + durum basina sayim ve cozulenlerin toplam cozum suresi (saat).
public sealed record SikayetSayimi(Guid? DepartmanId, SikayetDurumu Durum, CozumSekli? CozumSekli, int Adet, double ToplamCozumSaati);

// PDF rapordaki bir sikayet (sadece raporun ihtiyaci olan alanlar).
public sealed record RaporKaydi(string Baslik, Guid? DepartmanId, SikayetDurumu Durum, Oncelik Oncelik, CozumSekli? CozumSekli,
    DateTimeOffset Olusturma, DateTimeOffset? Cozum);
