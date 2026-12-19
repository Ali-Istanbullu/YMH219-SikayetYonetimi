namespace SikayetYonetimi.Application.Raporlar;

// Turkiye 2016'dan beri yil boyu UTC+3 (yaz/kis saati yok). Rapor tarihleri bu saatle gun sinirina cevrilir; sunucunun
// (Render) saat dilimi ayarina ya da isletim sisteminin saat dilimi veritabanina bagli kalinmaz.
public static class TurkiyeSaati
{
    public static readonly TimeSpan Ofset = TimeSpan.FromHours(3);

    public static DateTimeOffset GunBaslangici(DateOnly gun) => new(gun.ToDateTime(TimeOnly.MinValue), Ofset);

    public static DateTimeOffset Cevir(DateTimeOffset zaman) => zaman.ToOffset(Ofset);
}
