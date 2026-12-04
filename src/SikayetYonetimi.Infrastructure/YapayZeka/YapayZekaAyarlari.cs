namespace SikayetYonetimi.Infrastructure.YapayZeka;

// "YapayZeka" bolumu. Saglayici sonra secilecek (Ali karari); simdilik sadece "Yok".
// API anahtari geldiginde: Saglayici adi + YapayZeka__ApiAnahtari ortam degiskeni / user-secrets.
public sealed class YapayZekaAyarlari
{
    public const string Bolum = "YapayZeka";

    public string Saglayici { get; set; } = "Yok";
    public string? ApiAnahtari { get; set; }
}
