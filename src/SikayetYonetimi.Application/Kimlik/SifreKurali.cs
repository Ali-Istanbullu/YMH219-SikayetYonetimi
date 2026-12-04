using FluentValidation;

namespace SikayetYonetimi.Application.Kimlik;

// Ali karari (04.12): en az 8 karakter; buyuk harf, kucuk harf, rakam ve ozel karakter. Ayni kural Identity
// ayarlarinda da var (Infrastructure); burada kullaniciya alan alan Turkce mesaj vermek icin.
internal static class SifreKurali
{
    public const int EnAz = 8;
    public const int EnFazla = 128;

    public static IRuleBuilderOptions<T, string> GecerliSifre<T>(this IRuleBuilder<T, string> kural) => kural
        .NotEmpty().WithMessage("Şifre boş olamaz.")
        .MinimumLength(EnAz).WithMessage($"Şifre en az {EnAz} karakter olmalı.")
        .MaximumLength(EnFazla).WithMessage($"Şifre en fazla {EnFazla} karakter olabilir.")
        .Must(s => s.Any(char.IsUpper)).WithMessage("Şifrede en az bir büyük harf olmalı.")
        .Must(s => s.Any(char.IsLower)).WithMessage("Şifrede en az bir küçük harf olmalı.")
        .Must(s => s.Any(char.IsDigit)).WithMessage("Şifrede en az bir rakam olmalı.")
        .Must(s => s.Any(c => !char.IsLetterOrDigit(c))).WithMessage("Şifrede en az bir özel karakter olmalı (ör. ! . - _).");

    public static IRuleBuilderOptions<T, string> GecerliEposta<T>(this IRuleBuilder<T, string> kural) => kural
        .NotEmpty().WithMessage("E-posta boş olamaz.")
        .MaximumLength(256).WithMessage("E-posta en fazla 256 karakter olabilir.")
        .EmailAddress().WithMessage("Geçerli bir e-posta adresi girin.");

    public static IRuleBuilderOptions<T, string> GecerliAdSoyad<T>(this IRuleBuilder<T, string> kural) => kural
        .NotEmpty().WithMessage("Ad soyad boş olamaz.")
        .MaximumLength(100).WithMessage("Ad soyad en fazla 100 karakter olabilir.");
}
