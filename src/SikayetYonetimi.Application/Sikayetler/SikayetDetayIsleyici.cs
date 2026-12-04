using MediatR;
using SikayetYonetimi.Application.Depolar;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Domain.Departmanlar;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

internal sealed class SikayetDetayIsleyici(IKullaniciBaglami kullanici, ISikayetDeposu sikayetler, IDepartmanDeposu departmanlar)
    : IRequestHandler<SikayetDetaySorgusu, SikayetDetayDto>
{
    public async Task<SikayetDetayDto> Handle(SikayetDetaySorgusu sorgu, CancellationToken iptal)
    {
        Sikayet s = await sikayetler.GetirAsync(sorgu.SikayetId, kullanici, iptal);
        Departman? departman = s.DepartmanId is { } id ? await departmanlar.GetirAsync(id, iptal) : null;
        return SikayetDonusturucu.Detay(s, departman?.Ad);
    }
}
