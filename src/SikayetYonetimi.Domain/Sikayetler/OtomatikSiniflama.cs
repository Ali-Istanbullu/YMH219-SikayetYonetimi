namespace SikayetYonetimi.Domain.Sikayetler;

// Vatandas yapay zekayi kullanmadan gonderdiginde yapay zekanin sessizce buldugu departman ve duygu (Ali kararlari 15.12).
// Metin, oto-cozum ve hak bundan etkilenmez. Kizgin -> Yuksek oncelik (YapayZekaSonucu ile ayni kural).
public sealed record OtomatikSiniflama(Guid? DepartmanId, Duygu? Duygu)
{
    public Oncelik Oncelik => Duygu == Sikayetler.Duygu.Kizgin ? Oncelik.Yuksek : Oncelik.Normal;
}
