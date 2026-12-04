namespace SikayetYonetimi.Domain.Sikayetler;

// Sikayetin yasam dongusu:
//   OtoCozumBekliyor  -> yapay zeka cozum onerdi, vatandasin "Cozdu / Cozmedi" cevabi bekleniyor (3 gun)
//   Yonlendirilmemis  -> departman belli degil (yapay zeka yok / hak bitti / departman bulunamadi); admin atar
//   Departmanda       -> bir departmanin calisanlari ilgileniyor
//   Cozuldu           -> oto-cozum kabul edildi ya da calisan nihai cozumu yazdi (90 gun sonra silinir)
public enum SikayetDurumu
{
    OtoCozumBekliyor,
    Yonlendirilmemis,
    Departmanda,
    Cozuldu
}
