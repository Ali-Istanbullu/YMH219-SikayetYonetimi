using FluentValidation;

namespace SikayetYonetimi.Application.Sikayetler;

internal sealed class SikayetlerDogrulayici : AbstractValidator<SikayetlerSorgusu>
{
    public const int EnBuyukSayfa = 100;

    public SikayetlerDogrulayici()
    {
        RuleFor(s => s.Sayfa).GreaterThanOrEqualTo(1).WithMessage("Sayfa 1 ya da daha büyük olmalı.");
        RuleFor(s => s.SayfaBoyutu).InclusiveBetween(1, EnBuyukSayfa)
            .WithMessage($"Sayfa boyutu 1 ile {EnBuyukSayfa} arasında olmalı.");
    }
}
