using MediatR;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

// Role gore liste: vatandas kendi sikayetleri, calisan kendi departmani, admin hepsi (istege bagli departman filtresi).
// Calisan ve adminde yuksek oncelikli sikayetler once gelir; vatandasta sadece yeniden eskiye.
public sealed record SikayetlerSorgusu(SikayetDurumu? Durum = null, Guid? DepartmanId = null, int Sayfa = 1, int SayfaBoyutu = 20)
    : IRequest<SayfaDto<SikayetOzetiDto>>;
