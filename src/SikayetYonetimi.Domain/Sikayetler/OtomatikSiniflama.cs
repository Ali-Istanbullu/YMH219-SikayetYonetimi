namespace SikayetYonetimi.Domain.Sikayetler;

// Vatandas yapay zekayi kullanmadan gonderdiginde yapay zekanin sessizce buldugu departman, duygu ve oto-cozum
// (Ali kararlari 15.12). Vatandasin metni ve hakki bundan etkilenmez. Kurallar YapayZekaSonucu ile ayni:
// Kizgin -> Yuksek oncelik; oto-cozum doluysa vatandasa oneri gosterilir (-> OtoCozumBekliyor).
public sealed record OtomatikSiniflama(Guid? DepartmanId, Duygu? Duygu, string? OtoCozum = null)
{
    public Oncelik Oncelik => Duygu == Sikayetler.Duygu.Kizgin ? Oncelik.Yuksek : Oncelik.Normal;
    public bool OtoCozumVar => !string.IsNullOrWhiteSpace(OtoCozum);
}
