using FluentValidation;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class CalisanGuncelleDogrulayici : AbstractValidator<CalisanGuncelleKomutu>
{
    public CalisanGuncelleDogrulayici()
    {
        RuleFor(k => k.DepartmanId).NotEmpty().WithMessage("Departman seçin.");
    }
}
