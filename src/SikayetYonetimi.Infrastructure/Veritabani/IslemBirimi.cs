using Microsoft.EntityFrameworkCore;
using Npgsql;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Domain.Ortak;

namespace SikayetYonetimi.Infrastructure.Veritabani;

// Unit of Work: istek boyunca tek DbContext (Scoped); KaydetAsync butun degisiklikleri tek islemde yazar.
// Benzersizlik ihlali (ayni anda ayni departman adi gibi) kullaniciya anlasilir DomainHatasi olarak doner;
// baska veritabani hatalari sarilmaz (bug ya da altyapi sorunu: genel yakalayici loglar).
internal sealed class IslemBirimi(UygulamaVeritabani veritabani) : IIslemBirimi
{
    public async Task KaydetAsync(CancellationToken iptal)
    {
        try
        {
            await veritabani.SaveChangesAsync(iptal);
        }
        catch (DbUpdateException hata) when (hata.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new DomainHatasi("Bu kayıt zaten var (aynı ad ya da e-posta).");
        }
    }
}
