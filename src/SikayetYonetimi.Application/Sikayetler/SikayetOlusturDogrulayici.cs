using FluentValidation;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

internal sealed class SikayetOlusturDogrulayici : AbstractValidator<SikayetOlusturKomutu>
{
    public SikayetOlusturDogrulayici()
    {
        RuleFor(k => k.Baslik).NotEmpty().WithMessage("Başlık boş olamaz.")
            .MaximumLength(Sikayet.BaslikEnFazla).WithMessage($"Başlık en fazla {Sikayet.BaslikEnFazla} karakter olabilir.");
        RuleFor(k => k.Metin).NotEmpty().WithMessage("Şikayet metni boş olamaz.")
            .MaximumLength(Sikayet.MetinEnFazla).WithMessage($"Şikayet metni en fazla {Sikayet.MetinEnFazla} karakter olabilir.");
    }
}
