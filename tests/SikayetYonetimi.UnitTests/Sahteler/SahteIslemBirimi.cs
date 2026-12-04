using SikayetYonetimi.Application.Ortak;

namespace SikayetYonetimi.UnitTests.Sahteler;

public sealed class SahteIslemBirimi : IIslemBirimi
{
    public int KayitSayisi { get; private set; }

    public Task KaydetAsync(CancellationToken iptal)
    {
        KayitSayisi++;
        return Task.CompletedTask;
    }
}
