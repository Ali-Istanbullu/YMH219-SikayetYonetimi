namespace SikayetYonetimi.Contracts.YapayZeka;

// Vatandasin metni yapay zekadan gecince donen sonuc. Vatandas duzeltilmis metni gorup onaylar;
// sikayeti olustururken AnalizId'yi gonderir (sonuc sunucuda saklanir, istemci degistiremez).
public sealed record AnalizSonucuDto(
    Guid AnalizId,
    string DuzeltilmisMetin,
    string Oncelik,
    string? OnerilenDepartmanAdi,
    string? OtoCozum,
    int KalanHak);

// Vatandasin kalan yapay zeka hakki; hak bittiyse ne zaman yenilenecegi.
public sealed record KotaDurumuDto(int KalanHak, DateTimeOffset? YenilenmeZamani);

// Calisanin cevabinin kurumsal dile cevrilmis hali (calisan gorup onaylar).
public sealed record KurumsalCevapDto(string Metin);
