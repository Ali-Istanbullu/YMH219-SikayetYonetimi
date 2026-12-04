using MediatR;

namespace SikayetYonetimi.Application.Sikayetler;

// Vatandas sikayeti gonderir. AnalizId varsa: yapay zeka sonucu sunucudaki analizden alinir, Metin vatandasin
// onayladigi (duzeltilmis ya da kendi duzelttigi) metindir. AnalizId yoksa: yapay zekasiz (Yonlendirilmemis).
public sealed record SikayetOlusturKomutu(string Baslik, string Metin, Guid? AnalizId) : IRequest<Guid>;
