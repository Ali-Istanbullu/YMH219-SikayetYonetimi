using MediatR;
using SikayetYonetimi.Contracts.YapayZeka;

namespace SikayetYonetimi.Application.Sikayetler;

// Calisan: taslak cevabini kurumsal dile cevirt (calisan sonucu gorup onaylar, kendisi gonderir).
// Calisanlar icin kota yok (kota sadece vatandaslar icin, Ali karari 04.12).
public sealed record KurumsalDileCevirKomutu(string Metin) : IRequest<KurumsalCevapDto>;
