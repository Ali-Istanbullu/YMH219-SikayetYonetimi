using MediatR;

namespace SikayetYonetimi.Application.Sikayetler;

// Sikayeti gorebilen herkes (sahibi vatandas, departman calisani, admin) ekini indirebilir.
public sealed record EkIndirSorgusu(Guid SikayetId, Guid EkId) : IRequest<IndirilenEk>;

// Cagiran Icerik'i kapatmalidir (API dosyayi gonderince kapatir).
public sealed record IndirilenEk(Stream Icerik, string DosyaAdi, string IcerikTuru);
