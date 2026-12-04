using FluentValidation;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class CalisanOlusturDogrulayici : AbstractValidator<CalisanOlusturKomutu>
{
    public CalisanOlusturDogrulayici()
    {
        RuleFor(k => k.AdSoyad).GecerliAdSoyad();
        RuleFor(k => k.Eposta).GecerliEposta();
        RuleFor(k => k.DepartmanId).NotEmpty().WithMessage("Departman seçin.");
    }
}
