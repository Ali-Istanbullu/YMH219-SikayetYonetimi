using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

// Varlik -> DTO donusumleri elle (Ali karari 04.12): eksik alan derlemede yakalanir.
internal static class SikayetDonusturucu
{
    public static SikayetDetayDto Detay(Sikayet s, string? departmanAdi) => new(
        s.Id, s.VatandasId, s.Baslik, s.Metin, s.OrijinalMetin, s.Durum.ToString(), s.Oncelik.ToString(), s.Duygu?.ToString(),
        s.DepartmanId, departmanAdi, s.OtoCozumMetni, s.YapayZekaKullanildi, s.CozumSekli?.ToString(), s.OlusturmaZamani,
        s.CozumZamani,
        [.. s.Mesajlar.OrderBy(m => m.Zaman).Select(Mesaj)],
        [.. s.Ekler.Select(Ek)],
        [.. s.Hareketler.OrderBy(h => h.Zaman).Select(h =>
            new HareketDto(h.Tur.ToString(), h.KullaniciId, h.EskiDepartmanId, h.YeniDepartmanId, h.Aciklama, h.Zaman))]);

    public static MesajDto Mesaj(Mesaj m) => new(m.Id, m.GonderenId, m.VatandastanMi, m.Metin, m.NihaiCozumMu, m.Zaman);

    public static EkDto Ek(Ek e) => new(e.Id, e.DosyaAdi, e.IcerikTuru, e.Boyut);
}
