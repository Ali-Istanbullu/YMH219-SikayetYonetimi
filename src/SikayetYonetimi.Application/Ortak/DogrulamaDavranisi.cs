using FluentValidation;
using MediatR;

namespace SikayetYonetimi.Application.Ortak;

// MediatR hatti: her komut/sorgu handler'a gitmeden once o istek turunun FluentValidation dogrulayicilarindan gecer.
// Hata varsa handler hic calismaz, alan alan Turkce mesajlarla DogrulamaHatasi (-> 400) firlatilir.
internal sealed class DogrulamaDavranisi<TIstek, TCevap>(IEnumerable<IValidator<TIstek>> dogrulayicilar)
    : IPipelineBehavior<TIstek, TCevap> where TIstek : notnull
{
    public async Task<TCevap> Handle(TIstek istek, RequestHandlerDelegate<TCevap> sonraki, CancellationToken iptal)
    {
        if (dogrulayicilar.Any())
        {
            var baglam = new ValidationContext<TIstek>(istek);
            FluentValidation.Results.ValidationResult[] sonuclar =
                await Task.WhenAll(dogrulayicilar.Select(d => d.ValidateAsync(baglam, iptal)));
            Dictionary<string, string[]> hatalar = sonuclar
                .SelectMany(s => s.Errors)
                .GroupBy(h => h.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(h => h.ErrorMessage).Distinct().ToArray());
            if (hatalar.Count > 0)
            {
                throw new DogrulamaHatasi(hatalar);
            }
        }
        return await sonraki(iptal);
    }
}
