using FluentValidation;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class SifreBelirleDogrulayici : AbstractValidator<SifreBelirleKomutu>
{
    public SifreBelirleDogrulayici()
    {
        RuleFor(k => k.Kod).NotEmpty().WithMessage("Bağlantı kodu eksik.");
        RuleFor(k => k.YeniSifre).GecerliSifre();
    }
}
