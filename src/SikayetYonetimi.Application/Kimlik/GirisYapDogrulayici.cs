using FluentValidation;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class GirisYapDogrulayici : AbstractValidator<GirisYapKomutu>
{
    public GirisYapDogrulayici()
    {
        RuleFor(k => k.Eposta).NotEmpty().WithMessage("E-posta boş olamaz.");
        RuleFor(k => k.Sifre).NotEmpty().WithMessage("Şifre boş olamaz.");
    }
}
