using MediatR;

namespace SikayetYonetimi.Application.ArkaPlan;

// Arka plan servisi (gunde bir): 2 gunden eski yapay zeka analizleri silinir. Kota 24 saate, analizin gecerliligi
// 1 saate bakar; daha eski kayitta vatandasin metni gereksiz yere saklanmis olur (KVKK: veri en aza indirme).
// Sikayete baglanmis analizin metni zaten sikayette var. Donus: silinen kayit sayisi.
public sealed record EskiAnalizTemizligiKomutu : IRequest<int>;
