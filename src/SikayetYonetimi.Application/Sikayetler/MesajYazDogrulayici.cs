using FluentValidation;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

internal sealed class MesajYazDogrulayici : AbstractValidator<MesajYazKomutu>
{
    public MesajYazDogrulayici()
    {
        RuleFor(k => k.Metin).NotEmpty().WithMessage("Mesaj boş olamaz.")
            .MaximumLength(Mesaj.MetinEnFazla).WithMessage($"Mesaj en fazla {Mesaj.MetinEnFazla} karakter olabilir.");
    }
}
