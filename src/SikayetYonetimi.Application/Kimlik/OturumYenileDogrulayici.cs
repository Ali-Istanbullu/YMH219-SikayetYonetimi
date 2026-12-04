using FluentValidation;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class OturumYenileDogrulayici : AbstractValidator<OturumYenileKomutu>
{
    public OturumYenileDogrulayici()
    {
        RuleFor(k => k.YenilemeAnahtari).NotEmpty().WithMessage("Oturum bulunamadı; tekrar giriş yapın.");
    }
}
