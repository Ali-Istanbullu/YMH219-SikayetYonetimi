using Microsoft.AspNetCore.Identity;
using SikayetYonetimi.Application.Kullanicilar;

namespace SikayetYonetimi.Infrastructure.Kimlik;

internal sealed class KullaniciBilgisi(UserManager<Kullanici> kullanicilar) : IKullaniciBilgisi
{
    public async Task<string?> EpostaGetirAsync(Guid kullaniciId, CancellationToken iptal) =>
        (await kullanicilar.FindByIdAsync(kullaniciId.ToString()))?.Email;
}
