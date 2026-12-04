using SikayetYonetimi.Domain.Ortak;

namespace SikayetYonetimi.Domain.Sikayetler;

// Sikayet gecmisinin bir satiri: ne oldu, kim yapti (sistem ise bos), hangi departmandan hangisine, neden.
public sealed class SikayetHareketi : Varlik
{
    public const int AciklamaEnFazla = 1000;

    private SikayetHareketi()
    {
    }

    internal SikayetHareketi(Guid sikayetId, HareketTuru tur, Guid? kullaniciId, Guid? eskiDepartmanId, Guid? yeniDepartmanId,
        string? aciklama, DateTimeOffset zaman)
    {
        SikayetId = sikayetId;
        Tur = tur;
        KullaniciId = kullaniciId;
        EskiDepartmanId = eskiDepartmanId;
        YeniDepartmanId = yeniDepartmanId;
        Aciklama = aciklama;
        Zaman = zaman;
    }

    public Guid SikayetId { get; private set; }
    public HareketTuru Tur { get; private set; }
    public Guid? KullaniciId { get; private set; }
    public Guid? EskiDepartmanId { get; private set; }
    public Guid? YeniDepartmanId { get; private set; }
    public string? Aciklama { get; private set; }
    public DateTimeOffset Zaman { get; private set; }
}
