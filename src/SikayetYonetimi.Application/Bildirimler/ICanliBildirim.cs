namespace SikayetYonetimi.Application.Bildirimler;

// Calisan ekranina anlik bildirim (Ali karari 04.12: SignalR sadece calisanlara). Uygulamasi API'de (SignalR hub).
// Departmanin bagli calisanlari ve adminler alir.
public interface ICanliBildirim
{
    Task DepartmanaSikayetDustuAsync(Guid departmanId, Guid sikayetId, string baslik, string oncelik, CancellationToken iptal);

    Task YonlendirilmemisSikayetGeldiAsync(Guid sikayetId, string baslik, CancellationToken iptal);
}
