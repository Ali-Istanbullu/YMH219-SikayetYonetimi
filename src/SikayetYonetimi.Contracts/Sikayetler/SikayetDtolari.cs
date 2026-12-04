namespace SikayetYonetimi.Contracts.Sikayetler;

// API'nin sikayetle ilgili cevap sekilleri. Enum'lar metin olarak gider ("Departmanda", "Yuksek"):
// web (TypeScript) ve masaustu ayni degerleri okur, sayi sirasi degisse bile bozulmaz.

public sealed record SikayetOzetiDto(
    Guid Id,
    string Baslik,
    string Durum,
    string Oncelik,
    Guid? DepartmanId,
    string? DepartmanAdi,
    DateTimeOffset OlusturmaZamani,
    DateTimeOffset? CozumZamani);

public sealed record SikayetDetayDto(
    Guid Id,
    Guid VatandasId,
    string Baslik,
    string Metin,
    string OrijinalMetin,
    string Durum,
    string Oncelik,
    string? Duygu,
    Guid? DepartmanId,
    string? DepartmanAdi,
    string? OtoCozumMetni,
    bool YapayZekaKullanildi,
    string? CozumSekli,
    DateTimeOffset OlusturmaZamani,
    DateTimeOffset? CozumZamani,
    IReadOnlyList<MesajDto> Mesajlar,
    IReadOnlyList<EkDto> Ekler,
    IReadOnlyList<HareketDto> Hareketler);

public sealed record MesajDto(Guid Id, Guid GonderenId, bool VatandastanMi, string Metin, bool NihaiCozumMu, DateTimeOffset Zaman);

public sealed record EkDto(Guid Id, string DosyaAdi, string IcerikTuru, long Boyut);

public sealed record HareketDto(string Tur, Guid? KullaniciId, Guid? EskiDepartmanId, Guid? YeniDepartmanId, string? Aciklama,
    DateTimeOffset Zaman);

// Sayfali liste: Toplam tum sonuc sayisi, Ogeler istenen sayfa.
public sealed record SayfaDto<T>(IReadOnlyList<T> Ogeler, int Sayfa, int SayfaBoyutu, int Toplam);
