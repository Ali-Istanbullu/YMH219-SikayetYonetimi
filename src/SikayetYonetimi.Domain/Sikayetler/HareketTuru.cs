namespace SikayetYonetimi.Domain.Sikayetler;

// Sikayet gecmisinde gorunen olaylar (kim, ne zaman, neden).
public enum HareketTuru
{
    Olusturuldu,
    DepartmanaAtandi,
    Aktarildi,
    OtoCozumKabulEdildi,
    OtoCozumReddedildi,
    OtoCozumZamanAsimi,
    Cozuldu
}
