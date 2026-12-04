using FluentValidation;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

internal sealed class NihaiCozumYazDogrulayici : AbstractValidator<NihaiCozumYazKomutu>
{
    public NihaiCozumYazDogrulayici()
    {
        RuleFor(k => k.Metin).NotEmpty().WithMessage("Çözüm metni boş olamaz.")
            .MaximumLength(Mesaj.MetinEnFazla).WithMessage($"Çözüm metni en fazla {Mesaj.MetinEnFazla} karakter olabilir.");
    }
}
