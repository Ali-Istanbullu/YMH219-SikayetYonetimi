using SikayetYonetimi.Application.Bildirimler;
using SikayetYonetimi.Domain.Sikayetler;

namespace SikayetYonetimi.Application.Sikayetler;

// Sikayet bir departmana dustugunde o departmanin calisanlarina, yonlendirilmemis kaldiginda adminlere anlik bildirim.
// Oto-cozum bekleyen sikayet henuz kimseye dusmez.
internal static class CanliBildirimGonderici
{
    public static Task DurumaGoreAsync(ICanliBildirim bildirim, Sikayet sikayet, CancellationToken iptal) => sikayet.Durum switch
    {
        SikayetDurumu.Departmanda when sikayet.DepartmanId is { } departmanId =>
            bildirim.DepartmanaSikayetDustuAsync(departmanId, sikayet.Id, sikayet.Baslik, sikayet.Oncelik.ToString(), iptal),
        SikayetDurumu.Yonlendirilmemis => bildirim.YonlendirilmemisSikayetGeldiAsync(sikayet.Id, sikayet.Baslik, iptal),
        _ => Task.CompletedTask
    };
}
