namespace SikayetYonetimi.Contracts.Kimlik;

// Hesap ve oturum istek/cevap sekilleri.

public sealed record KayitIstegi(string AdSoyad, string Eposta, string Sifre);

public sealed record GirisIstegi(string Eposta, string Sifre);

public sealed record EpostaIstegi(string Eposta);

// Mail'deki baglantidan gelen kullanici kimligi ve tek kullanimlik kod.
public sealed record EpostaDogrulaIstegi(Guid KullaniciId, string Kod);

public sealed record SifreBelirleIstegi(Guid KullaniciId, string Kod, string YeniSifre);

// Masaustu yenileme anahtarini govdede gonderir; web'de anahtar HttpOnly cerezdedir (govde bos).
public sealed record OturumYenileIstegi(string? YenilemeAnahtari);

// Web'e donerken YenilemeAnahtari null'lanir (cereze yazilir, JavaScript goremez).
public sealed record OturumDto(string ErisimAnahtari, DateTimeOffset ErisimBitisi, string? YenilemeAnahtari,
    DateTimeOffset YenilemeBitisi, KullaniciDto Kullanici);

public sealed record KullaniciDto(Guid Id, string AdSoyad, string Eposta, string Rol, Guid? DepartmanId, string? DepartmanAdi);

public sealed record CalisanOlusturIstegi(string AdSoyad, string Eposta, Guid DepartmanId);

public sealed record CalisanGuncelleIstegi(Guid DepartmanId, bool Aktif);

// SifreBelirlendi: calisan mail'deki baglantiyla sifresini belirledi mi (admin "bekliyor" gorur).
public sealed record CalisanDto(Guid Id, string AdSoyad, string Eposta, Guid? DepartmanId, string? DepartmanAdi, bool Aktif,
    bool SifreBelirlendi);
