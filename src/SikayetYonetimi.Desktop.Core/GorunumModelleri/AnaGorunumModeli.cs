using SikayetYonetimi.Contracts.Bildirimler;
using SikayetYonetimi.Desktop.Core.Bildirimler;
using SikayetYonetimi.Desktop.Core.Oturum;

namespace SikayetYonetimi.Desktop.Core.GorunumModelleri;

// Ana pencere: kullanici, role gore menu, canli bildirimler, cikis.
// SignalR bildirimleri arka plan is parcaciginda gelir; arayuz is parcacigina (olusturuldugu baglam) aktarilir.
public sealed class AnaGorunumModeli : GorunumModeli
{
    private readonly OturumYoneticisi _oturum;
    private readonly ICanliBildirimIstemcisi _canli;
    private readonly SynchronizationContext? _arayuz = SynchronizationContext.Current;

    public AnaGorunumModeli(OturumYoneticisi oturum, ICanliBildirimIstemcisi canli)
    {
        _oturum = oturum;
        _canli = canli;
        _canli.SikayetDustu += b => ArayuzdeCalistir(() => YeniBildirim?.Invoke(b, "Departmanınıza yeni şikayet"));
        _canli.YonlendirilmemisSikayet += b => ArayuzdeCalistir(() => YeniBildirim?.Invoke(b, "Yönlendirilmemiş yeni şikayet"));
    }

    // (bildirim, baslik): ekran kosede bildirim gosterir ve bilet listesini yeniler.
    public event Action<SikayetBildirimiDto, string>? YeniBildirim;

    public string KullaniciAdi => _oturum.Kullanici?.AdSoyad ?? "";
    public bool AdminMi => _oturum.AdminMi;
    public string Baslik => _oturum.AdminMi
        ? $"Şikayet Yönetimi — Yönetici ({KullaniciAdi})"
        : $"Şikayet Yönetimi — {_oturum.Kullanici?.DepartmanAdi} ({KullaniciAdi})";

    public Task BaslatAsync(CancellationToken iptal) => _canli.BaslatAsync(iptal);

    // Pencere kapaniyor: canli baglanti kapanir, oturum ("Beni hatirla") korunur.
    public Task KapatAsync() => _canli.DurdurAsync();

    public async Task CikisYapAsync()
    {
        await _canli.DurdurAsync();
        await _oturum.CikisYapAsync();
    }

    private void ArayuzdeCalistir(Action is_)
    {
        if (_arayuz is null) is_();
        else _arayuz.Post(_ => is_(), null);
    }
}
