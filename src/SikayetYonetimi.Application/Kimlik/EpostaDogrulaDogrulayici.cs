using FluentValidation;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class EpostaDogrulaDogrulayici : AbstractValidator<EpostaDogrulaKomutu>
{
    public EpostaDogrulaDogrulayici()
    {
        RuleFor(k => k.Kod).NotEmpty().WithMessage("Doğrulama kodu eksik.");
    }
}
