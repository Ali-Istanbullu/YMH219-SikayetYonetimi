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

    public Task<bool> YukleAsync() => CalistirAsync(async () => Istatistik = await api.IstatistikAsync());
}
