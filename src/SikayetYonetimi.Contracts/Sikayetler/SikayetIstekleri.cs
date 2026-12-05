namespace SikayetYonetimi.Contracts.Sikayetler;

// API'ye gelen sikayet istek sekilleri (web ve masaustu ayni sekilleri gonderir).

// Vatandasin yapay zekaya gonderdigi ham metin (1 hak duser).
public sealed record SikayetAnalizIstegi(string Metin);

// AnalizId: vatandas analiz sonucunu onayladiysa; yoksa sikayet yapay zekasiz "Yonlendirilmemis" kuyruguna duser.
public sealed record SikayetOlusturIstegi(string Baslik, string Metin, Guid? AnalizId);

public sealed record OtoCozumCevabiIstegi(bool Cozdu);

public sealed record MesajIstegi(string Metin);

public sealed record NihaiCozumIstegi(string Metin);

public sealed record AktarmaIstegi(Guid YeniDepartmanId, string Sebep);

public sealed record DepartmanAtamaIstegi(Guid DepartmanId);

public sealed record KurumsalDilIstegi(string Metin);
