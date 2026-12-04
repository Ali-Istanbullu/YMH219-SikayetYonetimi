using FluentValidation;
using SikayetYonetimi.Domain.Departmanlar;

namespace SikayetYonetimi.Application.Departmanlar;

internal sealed class DepartmanKaydetDogrulayici : AbstractValidator<DepartmanKaydetKomutu>
{
    public DepartmanKaydetDogrulayici()
    {
        RuleFor(k => k.Ad).NotEmpty().WithMessage("Departman adı boş olamaz.")
            .MaximumLength(Departman.AdEnFazla).WithMessage($"Departman adı en fazla {Departman.AdEnFazla} karakter olabilir.");
    }
}
