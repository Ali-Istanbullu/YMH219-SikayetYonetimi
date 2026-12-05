using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace SikayetYonetimi.Api.Hatalar;

// Cercevenin kendi urettigi hata metinleri Ingilizce ("Unauthorized", "The value 'x' is not valid."). Kullaniciya
// (web ve masaustu ProblemDetails'teki title/errors'u gosterir) Turkce gitsin.
internal static class TurkceModelMesajlari
{
    public static void Uygula(DefaultModelBindingMessageProvider m)
    {
        m.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçersiz.");
        m.SetMissingBindRequiredValueAccessor(alan => $"{alan} değeri eksik.");
        m.SetMissingKeyOrValueAccessor(() => "Değer eksik.");
        m.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");
        m.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => $"'{deger}' değeri geçersiz.");
        m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Değer geçersiz.");
        m.SetUnknownValueIsInvalidAccessor(alan => $"{alan} için verilen değer geçersiz.");
        m.SetValueIsInvalidAccessor(deger => $"'{deger}' değeri geçersiz.");
        m.SetValueMustBeANumberAccessor(alan => $"{alan} bir sayı olmalı.");
        m.SetValueMustNotBeNullAccessor(alan => $"{alan} boş olamaz.");
        m.SetNonPropertyValueMustBeANumberAccessor(() => "Değer bir sayı olmalı.");
    }

    // Bizim HataYakalayici zaten Turkce baslik verir; burasi cercevenin kendi cevaplari (401/403 govdesiz, model
    // dogrulama 400, bilinmeyen adres 404, 405, 415).
    public static void BaslikVer(ProblemDetails problem)
    {
        string? turkce = problem.Status switch
        {
            400 => "Geçersiz istek",
            401 => "Giriş yapmanız gerekiyor",
            403 => "Yetkisiz işlem",
            404 => "Bulunamadı",
            405 => "Bu yöntem desteklenmiyor",
            413 => "İstek çok büyük",
            415 => "Desteklenmeyen içerik türü",
            429 => "Çok fazla istek",
            _ => null
        };
        // Sadece cercevenin Ingilizce varsayilan basliklarini degistir; bizimkilere dokunma.
        bool cerceveBasligi = problem.Title is null
            || problem.Title == Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(problem.Status ?? 0)
            || problem.Title == "One or more validation errors occurred.";
        if (turkce is not null && cerceveBasligi)
        {
            problem.Title = turkce;
        }
    }
}
