using SikayetYonetimi.Contracts.Departmanlar;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Desktop.Core.Api;
using SikayetYonetimi.Desktop.Core.Oturum;
using SikayetYonetimi.Desktop.Core.Ortak;

namespace SikayetYonetimi.Desktop.Core.GorunumModelleri;

// Bilet detayi. Calisan: cevap yazar (mesaj ya da nihai cozum), yapay zekayla kurumsal dile cevirip onizler, aktarir.
// Admin: departmana atar (Yonlendirilmemis kuyrugu) ya da baska departmana tasir; mesaj yazmaz.
// Kurallar sunucuda; buradaki "...Bilir" ozellikleri sadece dugmeleri acip kapatir.
public sealed class BiletDetayGorunumModeli(ApiIstemcisi api, OturumYoneticisi oturum) : GorunumModeli
{
    private SikayetDetayDto? _detay;
    private string _cevap = "";
    private string? _kurumsalOnizleme;
    private Guid? _seciliDepartmanId;
    private string _aktarmaSebebi = "";

    public Guid Id { get; private set; }
    public SikayetDetayDto? Detay { get => _detay; private set { Ayarla(ref _detay, value); DurumlariBildir(); } }
    public List<DepartmanDto> Departmanlar { get; private set; } = [];

    public string Cevap { get => _cevap; set => Ayarla(ref _cevap, value); }
    public string? KurumsalOnizleme { get => _kurumsalOnizleme; private set => Ayarla(ref _kurumsalOnizleme, value); }
    public Guid? SeciliDepartmanId { get => _seciliDepartmanId; set => Ayarla(ref _seciliDepartmanId, value); }
    public string AktarmaSebebi { get => _aktarmaSebebi; set => Ayarla(ref _aktarmaSebebi, value); }

    private bool Departmanda => Detay?.Durum == SikayetDurumlari.Departmanda;
    public bool CevapYazabilir => !oturum.AdminMi && Departmanda;
    public bool AktarabilirMi => !oturum.AdminMi && Departmanda;
    public bool AtayabilirMi => oturum.AdminMi && Detay?.Durum is SikayetDurumlari.Yonlendirilmemis or SikayetDurumlari.Departmanda;

    public string Ozet => Detay is null ? "" :
        $"{SikayetDurumlari.Ad(Detay.Durum)} · {SikayetDurumlari.OncelikAdi(Detay.Oncelik)} öncelik · " +
        $"{Detay.DepartmanAdi ?? "Departman yok"} · {Detay.OlusturmaZamani.LocalDateTime:g}";

    // Ekranda mesajlasma: eskiden yeniye.
    public IEnumerable<string> MesajSatirlari => Detay?.Mesajlar.Select(m =>
        $"[{m.Zaman.LocalDateTime:g}] {(m.NihaiCozumMu ? "NİHAİ ÇÖZÜM" : m.VatandastanMi ? "Vatandaş" : "Yetkili")}: {m.Metin}") ?? [];

    public IEnumerable<string> GecmisSatirlari => Detay?.Hareketler.Select(h =>
        $"[{h.Zaman.LocalDateTime:g}] {SikayetDurumlari.HareketAdi(h.Tur)}{(h.Aciklama is null ? "" : $" — {h.Aciklama}")}") ?? [];

    public Task<bool> YukleAsync(Guid id) => CalistirAsync(async () =>
    {
        Id = id;
        Task<SikayetDetayDto> detay = api.SikayetDetayAsync(id);
        Task<List<DepartmanDto>> departmanlar = api.DepartmanlariListeleAsync(sadeceAktif: true);
        await Task.WhenAll(detay, departmanlar);
        Departmanlar = await departmanlar;
        Degisti(nameof(Departmanlar));
        Detay = await detay;
    });

    public Task<bool> MesajGonderAsync() => CevapGonderAsync(nihai: false);

    public Task<bool> NihaiCozumGonderAsync() => CevapGonderAsync(nihai: true);

    // Cevap kutusundaki metin yapay zekayla kurumsal dile cevrilir; calisan onizler, isterse kullanir (kendiliginden gitmez).
    public Task<bool> KurumsalDileCevirAsync()
    {
        if (BosMu(Cevap, "Önce çevrilecek cevabı yazın.")) return Task.FromResult(false);
        return CalistirAsync(async () => KurumsalOnizleme = (await api.KurumsalDileCevirAsync(Cevap.Trim())).Metin);
    }

    public void OnizlemeyiKullan()
    {
        if (KurumsalOnizleme is null) return;
        Cevap = KurumsalOnizleme;
        KurumsalOnizleme = null;
    }

    public void OnizlemeyiAt() => KurumsalOnizleme = null;

    public Task<bool> AktarAsync()
    {
        if (SeciliDepartmanId is not { } hedef) { Hata = "Aktarılacak departmanı seçin."; return Task.FromResult(false); }
        if (BosMu(AktarmaSebebi, "Aktarma sebebini yazın.")) return Task.FromResult(false);
        // Aktarilan bilet calisanin departmanindan cikar, artik goremez: true donunce ekran kapanir (yeniden yuklenmez).
        return CalistirAsync(() => api.AktarAsync(Id, hedef, AktarmaSebebi.Trim()));
    }

    public Task<bool> DepartmanaAtaAsync()
    {
        if (SeciliDepartmanId is not { } hedef) { Hata = "Departman seçin."; return Task.FromResult(false); }
        return CalistirAsync(async () =>
        {
            await api.DepartmanaAtaAsync(Id, hedef);
            Detay = await api.SikayetDetayAsync(Id);
        });
    }

    public async Task<(string DosyaAdi, byte[] Icerik)?> EkIndirAsync(Guid ekId)
    {
        EkDto? ek = Detay?.Ekler.FirstOrDefault(e => e.Id == ekId);
        if (ek is null) return null;
        byte[]? icerik = null;
        return await CalistirAsync(async () => icerik = await api.EkIndirAsync(Id, ekId)) ? (ek.DosyaAdi, icerik!) : null;
    }

    private Task<bool> CevapGonderAsync(bool nihai)
    {
        if (BosMu(Cevap, "Cevap boş olamaz.")) return Task.FromResult(false);
        return CalistirAsync(async () =>
        {
            if (nihai) await api.NihaiCozumYazAsync(Id, Cevap.Trim());
            else await api.MesajYazAsync(Id, Cevap.Trim());
            Cevap = "";
            KurumsalOnizleme = null;
            Detay = await api.SikayetDetayAsync(Id);
        });
    }

    private bool BosMu(string metin, string mesaj)
    {
        if (!string.IsNullOrWhiteSpace(metin)) return false;
        Hata = mesaj;
        return true;
    }

    private void DurumlariBildir()
    {
        foreach (string ad in new[] { nameof(CevapYazabilir), nameof(AktarabilirMi), nameof(AtayabilirMi), nameof(Ozet),
                     nameof(MesajSatirlari), nameof(GecmisSatirlari) })
        {
            Degisti(ad);
        }
    }
}
