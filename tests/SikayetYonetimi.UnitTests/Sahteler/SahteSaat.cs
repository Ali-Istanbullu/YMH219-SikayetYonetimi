using SikayetYonetimi.Application.Ortak;

namespace SikayetYonetimi.UnitTests.Sahteler;

public sealed class SahteSaat : ISaat
{
    public DateTimeOffset Simdi { get; set; } = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    public void Ilerlet(TimeSpan sure) => Simdi += sure;
}
