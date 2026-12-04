using FluentValidation;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

internal sealed class KurumsalDileCevirDogrulayici : AbstractValidator<KurumsalDileCevirKomutu>
{
    public KurumsalDileCevirDogrulayici()
    {
        RuleFor(k => k.Metin).NotEmpty().WithMessage("Metin boş olamaz.")
            .MaximumLength(Mesaj.MetinEnFazla).WithMessage($"Metin en fazla {Mesaj.MetinEnFazla} karakter olabilir.");
    }
}
