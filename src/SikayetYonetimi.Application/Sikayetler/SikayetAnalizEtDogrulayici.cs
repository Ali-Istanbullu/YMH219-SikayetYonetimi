using FluentValidation;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

internal sealed class SikayetAnalizEtDogrulayici : AbstractValidator<SikayetAnalizEtKomutu>
{
    public SikayetAnalizEtDogrulayici()
    {
        RuleFor(k => k.Metin).NotEmpty().WithMessage("Şikayet metni boş olamaz.")
            .MaximumLength(Sikayet.MetinEnFazla).WithMessage($"Şikayet metni en fazla {Sikayet.MetinEnFazla} karakter olabilir.");
    }
}
