using FluentValidation;
using MediatR;

namespace SikayetYonetimi.Application.Raporlar;

// Admin: secilen tarih araliginda OLUSTURULAN sikayetlerin istatistigi ve listesi, PDF olarak (Ali karari 17.12).
public sealed record IstatistikRaporuSorgusu(DateOnly Baslangic, DateOnly Bitis) : IRequest<RaporDosyasi>;

internal sealed class IstatistikRaporuDogrulayici : AbstractValidator<IstatistikRaporuSorgusu>
{
    public const int EnUzunAralikGun = 366;

    public IstatistikRaporuDogrulayici()
    {
        RuleFor(s => s.Bitis).GreaterThanOrEqualTo(s => s.Baslangic)
            .WithMessage("Bitiş tarihi başlangıç tarihinden önce olamaz.");
        RuleFor(s => s).Must(s => s.Bitis.DayNumber - s.Baslangic.DayNumber < EnUzunAralikGun)
            .WithMessage($"Rapor aralığı en fazla {EnUzunAralikGun} gün olabilir.");
    }
}
