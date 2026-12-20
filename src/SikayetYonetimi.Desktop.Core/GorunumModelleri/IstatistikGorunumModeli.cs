using SikayetYonetimi.Contracts.Istatistik;
using SikayetYonetimi.Desktop.Core.Api;

namespace SikayetYonetimi.Desktop.Core.GorunumModelleri;

// Admin istatistigi: grafiklerin verisi.
public sealed class IstatistikGorunumModeli(ApiIstemcisi api) : GorunumModeli
{
    private IstatistikDto? _istatistik;

    public IstatistikDto? Istatistik { get => _istatistik; private set { Ayarla(ref _istatistik, value); Degisti(nameof(Ozet)); } }

    public string Ozet => Istatistik is null ? "" :
        $"Toplam {Istatistik.ToplamSikayet} şikayet · {Istatistik.Yonlendirilmemis} yönlendirilmemiş · " +
        $"{Istatistik.OtoCozumBekleyen} vatandaş cevabı bekliyor · oto-çözüm oranı %{Istatistik.OtoCozumOrani * 100:0.#}";

    // Pasta grafik: cozulenlerin ne kadari otomatik cozumle kapandi.
    public IReadOnlyList<(string Ad, int Adet)> CozumDagilimi
    {
        get
        {
            if (Istatistik is null) return [];
            return [("Otomatik çözüm", Istatistik.OtoCozumleKapanan),
                ("Çalışan çözdü", Istatistik.ToplamCozulen - Istatistik.OtoCozumleKapanan)];
        }
    }

    // Cubuk grafigin dikey ekseninde cizgi araligi: sikayet sayisi tam sayi, adim en az 1 ve en cok ~8 cizgi.
    public int EksenAdimi
    {
        get
        {
            int enBuyuk = Istatistik?.Departmanlar.Select(d => Math.Max(d.Acik, d.Cozulen)).DefaultIfEmpty(0).Max() ?? 0;
            return Math.Max(1, (int)Math.Ceiling(enBuyuk / 8.0));
        }
    }

    public Task<bool> YukleAsync() => CalistirAsync(async () => Istatistik = await api.IstatistikAsync());

    // ---- PDF rapor (Ali karari 17.12): varsayilan donem bu ayin basindan bugune ----
    private DateTime _raporBaslangic = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime _raporBitis = DateTime.Today;

    public DateTime RaporBaslangic { get => _raporBaslangic; set => Ayarla(ref _raporBaslangic, value.Date); }
    public DateTime RaporBitis { get => _raporBitis; set => Ayarla(ref _raporBitis, value.Date); }

    public string RaporDosyaAdi => $"sikayet-raporu-{RaporBaslangic:yyyyMMdd}-{RaporBitis:yyyyMMdd}.pdf";

    // Sunucu PDF'i uretir; tarih hatalari (bitis once, 366 gunden uzun) sunucudan Hata'ya gelir. Basarisizsa null.
    public async Task<byte[]?> RaporIndirAsync()
    {
        byte[]? pdf = null;
        return await CalistirAsync(async () => pdf = await api.IstatistikRaporuAsync(
            DateOnly.FromDateTime(RaporBaslangic), DateOnly.FromDateTime(RaporBitis))) ? pdf : null;
    }
}
