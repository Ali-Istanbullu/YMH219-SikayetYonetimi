using FluentValidation;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class DogrulamaMailiniTekrarGonderDogrulayici : AbstractValidator<DogrulamaMailiniTekrarGonderKomutu>
{
    public DogrulamaMailiniTekrarGonderDogrulayici()
    {
        RuleFor(k => k.Eposta).GecerliEposta();
    }
}
