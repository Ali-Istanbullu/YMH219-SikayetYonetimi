namespace SikayetYonetimi.Domain.Sikayetler;

// Yapay zekanin bir sikayet icin verdigi karar (deger nesnesi). Hangi saglayicidan geldigini Domain bilmez.
//   OnerilenDepartmanId: bos ise uygun departman bulunamadi (-> Yonlendirilmemis)
//   OtoCozum: bos degilse kucuk bir sorun, vatandasa cozum onerildi (-> OtoCozumBekliyor)
public sealed record YapayZekaSonucu(Duygu Duygu, Guid? OnerilenDepartmanId, string? OtoCozum)
{
    public Oncelik Oncelik => Duygu == Duygu.Kizgin ? Oncelik.Yuksek : Oncelik.Normal;

    public bool OtoCozumVar => !string.IsNullOrWhiteSpace(OtoCozum);
}
