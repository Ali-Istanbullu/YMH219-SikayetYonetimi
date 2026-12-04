using MediatR;

namespace SikayetYonetimi.Application.ArkaPlan;

// Arka plan servisi (gunde bir): cozulmus ve 90 gunu gecmis sikayetler ekleriyle silinir (Ali karari 04.12).
// Donus: silinen sikayet sayisi. Parti parti: binlerce kaydi tek islemde silip veritabanini kilitlemesin.
public sealed record EskiSikayetTemizligiKomutu(int PartiBoyutu = 500) : IRequest<int>;
