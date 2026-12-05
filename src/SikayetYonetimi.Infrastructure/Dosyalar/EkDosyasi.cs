namespace SikayetYonetimi.Infrastructure.Dosyalar;

// Ek dosyasinin icerigi (veritabaninda). Anahtar sunucunun urettigi GUID (32 hex); kullanicinin verdigi dosya adi
// burada yok (o Ek kaydinda). Sikayet ile ayni islemde yazilir: yarim kayit ya da sahipsiz dosya kalmaz.
public sealed class EkDosyasi
{
    public string Anahtar { get; set; } = "";
    public byte[] Icerik { get; set; } = [];
    public DateTimeOffset OlusturmaZamani { get; set; }
}
