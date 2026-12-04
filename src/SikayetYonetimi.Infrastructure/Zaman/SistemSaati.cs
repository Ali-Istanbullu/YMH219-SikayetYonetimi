using SikayetYonetimi.Application.Ortak;

namespace SikayetYonetimi.Infrastructure.Zaman;

internal sealed class SistemSaati(TimeProvider zaman) : ISaat
{
    public DateTimeOffset Simdi => zaman.GetUtcNow();
}
