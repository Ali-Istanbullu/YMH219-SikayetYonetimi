using FluentValidation;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class SifreSifirlamaIsteDogrulayici : AbstractValidator<SifreSifirlamaIsteKomutu>
{
    public SifreSifirlamaIsteDogrulayici()
    {
        RuleFor(k => k.Eposta).GecerliEposta();
    }
}
