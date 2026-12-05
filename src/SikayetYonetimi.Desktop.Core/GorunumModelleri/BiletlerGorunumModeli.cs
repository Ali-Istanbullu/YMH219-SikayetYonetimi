using System.ComponentModel;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Desktop.Core.Api;
using SikayetYonetimi.Desktop.Core.Ortak;

namespace SikayetYonetimi.Desktop.Core.GorunumModelleri;

// Bilet listesi. Calisan: kendi departmani (sunucu zaten filtreler). Admin: hepsi ya da sadece Yonlendirilmemis kuyrugu.
// Siralama sunucuda: yuksek oncelik once, sonra yeniden eskiye.
public sealed class BiletlerGorunumModeli(ApiIstemcisi api) : GorunumModeli
{
    public const int SayfaBoyutu = 50;

    private string? _durumFiltresi;
    private int _sayfa = 1;
    private int _toplam;

    public BindingList<BiletSatiri> Biletler { get; } = [];

    // Sadece Yonlendirilmemis kuyrugu (admin sekmesi): filtre sabit.
    public bool YonlendirilmemisKuyrugu { get; init; }

    // null: hepsi. Degisince ilk sayfaya donulur.
    public string? DurumFiltresi
    {
        get => YonlendirilmemisKuyrugu ? SikayetDurumlari.Yonlendirilmemis : _durumFiltresi;
        set
        {
            if (Ayarla(ref _durumFiltresi, value)) _sayfa = 1;
        }
    }

    public int Sayfa => _sayfa;
    public int Toplam { get => _toplam; private set => Ayarla(ref _toplam, value); }
    public int SayfaSayisi => Math.Max(1, (int)Math.Ceiling(Toplam / (double)SayfaBoyutu));
    public string SayfaBilgisi => $"Sayfa {Sayfa} / {SayfaSayisi} — {Toplam} bilet";

    public Task<bool> YukleAsync() => CalistirAsync(async () =>
    {
        SayfaDto<SikayetOzetiDto> sayfa = await api.SikayetleriListeleAsync(DurumFiltresi, null, _sayfa, SayfaBoyutu);
        Biletler.RaiseListChangedEvents = false;
        Biletler.Clear();
        foreach (SikayetOzetiDto s in sayfa.Ogeler)
        {
            Biletler.Add(new BiletSatiri(s));
        }
        Biletler.RaiseListChangedEvents = true;
        Biletler.ResetBindings();
        Toplam = sayfa.Toplam;
        Degisti(nameof(Sayfa));
        Degisti(nameof(SayfaSayisi));
        Degisti(nameof(SayfaBilgisi));
    });

    public Task<bool> SonrakiSayfaAsync()
    {
        if (_sayfa >= SayfaSayisi) return Task.FromResult(false);
        _sayfa++;
        return YukleAsync();
    }

    public Task<bool> OncekiSayfaAsync()
    {
        if (_sayfa <= 1) return Task.FromResult(false);
        _sayfa--;
        return YukleAsync();
    }
}

// Tablodaki bir satir (Turkce gorunen degerler).
public sealed class BiletSatiri(SikayetOzetiDto ozet)
{
    public Guid Id { get; } = ozet.Id;
    public string Baslik { get; } = ozet.Baslik;
    public string Durum { get; } = SikayetDurumlari.Ad(ozet.Durum);
    public string Oncelik { get; } = SikayetDurumlari.OncelikAdi(ozet.Oncelik);
    public bool YuksekOncelik { get; } = ozet.Oncelik == "Yuksek";
    public string Departman { get; } = ozet.DepartmanAdi ?? "—";
    public DateTime Olusturma { get; } = ozet.OlusturmaZamani.LocalDateTime;
    public DateTime? Cozum { get; } = ozet.CozumZamani?.LocalDateTime;
}
