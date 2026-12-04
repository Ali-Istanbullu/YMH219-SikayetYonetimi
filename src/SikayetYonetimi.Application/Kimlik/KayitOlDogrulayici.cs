using FluentValidation;

namespace SikayetYonetimi.Application.Kimlik;

internal sealed class KayitOlDogrulayici : AbstractValidator<KayitOlKomutu>
{
    public KayitOlDogrulayici()
    {
        RuleFor(k => k.AdSoyad).GecerliAdSoyad();
        RuleFor(k => k.Eposta).GecerliEposta();
        RuleFor(k => k.Sifre).GecerliSifre();
    }
}
