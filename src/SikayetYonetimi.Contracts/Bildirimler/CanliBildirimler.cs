namespace SikayetYonetimi.Contracts.Bildirimler;

// SignalR ile calisanlara giden anlik bildirimler. Hub adresi ve metot adlari web ile masaustu arasinda ortak.
public static class CanliBildirimAdlari
{
    public const string HubAdresi = "/hub/bildirimler";

    // Departmana yeni sikayet dustu (o departmanin calisanlarina).
    public const string SikayetDustu = "SikayetDustu";

    // Yapay zekasiz gelen sikayet "Yonlendirilmemis" kuyrugunda (adminlere).
    public const string YonlendirilmemisSikayet = "YonlendirilmemisSikayet";
}

public sealed record SikayetBildirimiDto(Guid SikayetId, string Baslik, string? Oncelik);
