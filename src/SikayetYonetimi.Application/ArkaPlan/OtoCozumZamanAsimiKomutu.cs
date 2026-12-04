using MediatR;

namespace SikayetYonetimi.Application.ArkaPlan;

// Arka plan servisi (saatte bir): 3 gun cevapsiz kalan oto-cozumler departmana duser. Donus: islenen sikayet sayisi.
public sealed record OtoCozumZamanAsimiKomutu(int PartiBoyutu = 200) : IRequest<int>;
