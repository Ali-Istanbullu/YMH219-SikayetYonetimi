using SikayetYonetimi.Domain.Ortak;

namespace SikayetYonetimi.Domain.Sikayetler;

// Sikayet altindaki yazisma (vatandas <-> calisan). Calisanin son "nihai cozum" mesaji isaretlidir.
// Sadece Sikayet olusturur (kapsulleme: disaridan mesaj eklenemez, kurallar Sikayet'te).
public sealed class Mesaj : Varlik
{
    public const int MetinEnFazla = 4000;

    private Mesaj()
    {
        Metin = "";
    }

    internal Mesaj(Guid sikayetId, Guid gonderenId, bool vatandastanMi, string metin, bool nihaiCozumMu, DateTimeOffset zaman)
    {
        SikayetId = sikayetId;
        GonderenId = Kontrol.Kimlik(gonderenId, "Gönderen");
        VatandastanMi = vatandastanMi;
        Metin = Kontrol.Metin(metin, "Mesaj", MetinEnFazla);
        NihaiCozumMu = nihaiCozumMu;
        Zaman = zaman;
    }

    public Guid SikayetId { get; private set; }
    public Guid GonderenId { get; private set; }
    public bool VatandastanMi { get; private set; }
    public string Metin { get; private set; }
    public bool NihaiCozumMu { get; private set; }
    public DateTimeOffset Zaman { get; private set; }
}
