using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SikayetYonetimi.Contracts.Departmanlar;
using SikayetYonetimi.Contracts.Istatistik;
using SikayetYonetimi.Contracts.Kimlik;
using SikayetYonetimi.Contracts.Ortak;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Contracts.YapayZeka;

namespace SikayetYonetimi.Desktop.Core.Api;

// Masaustunun API istemcisi: /api/v1 uclarinin hepsi buradan. Oturum anahtarlari burada tutulur.
//  - Erisim anahtari Bearer basligiyla gider. 401 gelirse yenileme anahtariyla BIR kez yenilenir, istek tekrarlanir
//    (ayni anda gelen 401'ler tek yenilemeyi bekler). Yenileme de olmazsa OturumDustu olayi.
//  - Her yenilemede yenileme anahtari degisir (sunucu rotasyonu): OturumYenilendi olayi yenisini bildirir
//    ("Beni hatirla" acikse diske yeniden yazilsin).
//  - Hata cevabi (ProblemDetails) ApiHatasi'na cevrilir; mesaj Turkce, kullaniciya aynen gosterilir.
// HttpMessageHandler disaridan: uygulamada gercek ag, testte bellekteki API (WebApplicationFactory) ya da sahte sunucu.
public sealed class ApiIstemcisi : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _http;
    private readonly SemaphoreSlim _yenilemeKilidi = new(1, 1);
    private OturumDto? _oturum;
    // HttpClient.BaseAddress ilk istekten sonra degistirilemez; kullanici adresi duzeltip tekrar denediginde
    // patliyordu. Taban adres burada tutulur, her istek mutlak adresle gider.
    private Uri? _apiTabani;

    public ApiIstemcisi(HttpMessageHandler isleyici)
    {
        _http = new HttpClient(isleyici, disposeHandler: false) { Timeout = TimeSpan.FromSeconds(30) };
    }

    public Uri? SunucuAdresi { get; private set; }
    public OturumDto? Oturum => _oturum;

    public event Action<OturumDto>? OturumYenilendi;
    public event Action? OturumDustu;

    // "https://sunucu" ya da "https://sunucu:7180". Sondaki /'lar ve /api yolu kullanicidan beklenmez.
    public void SunucuyuAyarla(Uri adres)
    {
        if (adres.Scheme != Uri.UriSchemeHttps && adres.Scheme != Uri.UriSchemeHttp)
        {
            throw new ArgumentException("Sunucu adresi http:// ya da https:// ile başlamalı.", nameof(adres));
        }
        SunucuAdresi = new Uri(adres.GetLeftPart(UriPartial.Authority) + "/");
        _apiTabani = new Uri(SunucuAdresi, "api/v1/");
    }

    // ---------------- Kimlik ----------------

    public async Task<OturumDto> GirisYapAsync(string eposta, string sifre, CancellationToken iptal = default)
    {
        OturumDto oturum = await GonderAsync<OturumDto>(HttpMethod.Post, "kimlik/giris", new GirisIstegi(eposta, sifre), iptal, yenilemeDenenmesin: true);
        _oturum = oturum;
        return oturum;
    }

    // Kayitli anahtarla ("Beni hatirla") oturumu geri getirir. Anahtar gecersizse ApiHatasi(401).
    public async Task<OturumDto> KayitliOturumlaGirAsync(string yenilemeAnahtari, CancellationToken iptal = default)
    {
        OturumDto oturum = await GonderAsync<OturumDto>(HttpMethod.Post, "kimlik/oturum-yenileme", new OturumYenileIstegi(yenilemeAnahtari), iptal,
            yenilemeDenenmesin: true);
        _oturum = oturum;
        return oturum;
    }

    // Sunucuya ulasilamasa da bu cihazda oturum biter.
    public async Task CikisYapAsync(CancellationToken iptal = default)
    {
        string? anahtar = _oturum?.YenilemeAnahtari;
        _oturum = null;
        if (anahtar is null)
        {
            return;
        }
        try
        {
            await GonderAsync<object>(HttpMethod.Post, "kimlik/cikis", new OturumYenileIstegi(anahtar), iptal, yenilemeDenenmesin: true);
        }
        catch (ApiHatasi)
        {
            // sunucu kapali / anahtar zaten gecersiz: yerelde cikis yine tamam
        }
    }

    // ---------------- Sikayetler ----------------

    public Task<SayfaDto<SikayetOzetiDto>> SikayetleriListeleAsync(string? durum, Guid? departmanId, int sayfa, int sayfaBoyutu,
        CancellationToken iptal = default)
    {
        var sorgu = new List<string> { $"sayfa={sayfa}", $"sayfaBoyutu={sayfaBoyutu}" };
        if (durum is not null) sorgu.Add($"durum={Uri.EscapeDataString(durum)}");
        if (departmanId is { } d) sorgu.Add($"departmanId={d}");
        return GonderAsync<SayfaDto<SikayetOzetiDto>>(HttpMethod.Get, "sikayetler?" + string.Join('&', sorgu), null, iptal);
    }

    public Task<SikayetDetayDto> SikayetDetayAsync(Guid id, CancellationToken iptal = default) =>
        GonderAsync<SikayetDetayDto>(HttpMethod.Get, $"sikayetler/{id}", null, iptal);

    public Task<MesajDto> MesajYazAsync(Guid id, string metin, CancellationToken iptal = default) =>
        GonderAsync<MesajDto>(HttpMethod.Post, $"sikayetler/{id}/mesajlar", new MesajIstegi(metin), iptal);

    public Task NihaiCozumYazAsync(Guid id, string metin, CancellationToken iptal = default) =>
        GonderAsync<object>(HttpMethod.Post, $"sikayetler/{id}/nihai-cozum", new NihaiCozumIstegi(metin), iptal);

    public Task AktarAsync(Guid id, Guid yeniDepartmanId, string sebep, CancellationToken iptal = default) =>
        GonderAsync<object>(HttpMethod.Post, $"sikayetler/{id}/aktarim", new AktarmaIstegi(yeniDepartmanId, sebep), iptal);

    public Task DepartmanaAtaAsync(Guid id, Guid departmanId, CancellationToken iptal = default) =>
        GonderAsync<object>(HttpMethod.Put, $"sikayetler/{id}/departman", new DepartmanAtamaIstegi(departmanId), iptal);

    public async Task<byte[]> EkIndirAsync(Guid id, Guid ekId, CancellationToken iptal = default)
    {
        using HttpResponseMessage cevap = await IstekAsync(() => new HttpRequestMessage(HttpMethod.Get, $"sikayetler/{id}/ekler/{ekId}"), iptal, false);
        return await cevap.Content.ReadAsByteArrayAsync(iptal);
    }

    public Task<KurumsalCevapDto> KurumsalDileCevirAsync(string metin, CancellationToken iptal = default) =>
        GonderAsync<KurumsalCevapDto>(HttpMethod.Post, "kurumsal-dil-cevirileri", new KurumsalDilIstegi(metin), iptal);

    // ---------------- Yonetim ----------------

    public Task<List<DepartmanDto>> DepartmanlariListeleAsync(bool sadeceAktif, CancellationToken iptal = default) =>
        GonderAsync<List<DepartmanDto>>(HttpMethod.Get, $"departmanlar?sadeceAktif={(sadeceAktif ? "true" : "false")}", null, iptal);

    public Task<DepartmanDto> DepartmanEkleAsync(string ad, CancellationToken iptal = default) =>
        GonderAsync<DepartmanDto>(HttpMethod.Post, "departmanlar", new DepartmanIstegi(ad), iptal);

    public Task<DepartmanDto> DepartmanGuncelleAsync(Guid id, string ad, bool aktif, CancellationToken iptal = default) =>
        GonderAsync<DepartmanDto>(HttpMethod.Put, $"departmanlar/{id}", new DepartmanIstegi(ad, aktif), iptal);

    public Task<List<CalisanDto>> CalisanlariListeleAsync(CancellationToken iptal = default) =>
        GonderAsync<List<CalisanDto>>(HttpMethod.Get, "calisanlar", null, iptal);

    public Task<CalisanDto> CalisanOlusturAsync(string adSoyad, string eposta, Guid departmanId, CancellationToken iptal = default) =>
        GonderAsync<CalisanDto>(HttpMethod.Post, "calisanlar", new CalisanOlusturIstegi(adSoyad, eposta, departmanId), iptal);

    public Task<CalisanDto> CalisanGuncelleAsync(Guid id, Guid departmanId, bool aktif, CancellationToken iptal = default) =>
        GonderAsync<CalisanDto>(HttpMethod.Put, $"calisanlar/{id}", new CalisanGuncelleIstegi(departmanId, aktif), iptal);

    public Task<IstatistikDto> IstatistikAsync(CancellationToken iptal = default) =>
        GonderAsync<IstatistikDto>(HttpMethod.Get, "istatistikler", null, iptal);

    // Tarih aralikli PDF istatistik raporu (sunucuda uretilir). Tarihler kulturden bagimsiz yyyy-MM-dd gider.
    public async Task<byte[]> IstatistikRaporuAsync(DateOnly baslangic, DateOnly bitis, CancellationToken iptal = default)
    {
        string yol = $"istatistikler/rapor?baslangic={baslangic.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}" +
                     $"&bitis={bitis.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";
        using HttpResponseMessage cevap = await IstekAsync(() => new HttpRequestMessage(HttpMethod.Get, yol), iptal, false);
        return await cevap.Content.ReadAsByteArrayAsync(iptal);
    }

    // SignalR baglanirken (ve yeniden baglanirken) kullanilir: anahtarin suresi bitmek uzereyse once yenilenir.
    public async Task<string?> GecerliErisimAnahtariAsync(CancellationToken iptal = default)
    {
        OturumDto? oturum = _oturum;
        if (oturum is null) return null;
        if (oturum.ErisimBitisi - DateTimeOffset.UtcNow > TimeSpan.FromMinutes(1)) return oturum.ErisimAnahtari;
        return await YenileAsync(oturum.ErisimAnahtari, iptal);
    }

    // ---------------- Ic isleyis ----------------

    private async Task<T> GonderAsync<T>(HttpMethod yontem, string yol, object? govde, CancellationToken iptal, bool yenilemeDenenmesin = false)
    {
        using HttpResponseMessage cevap = await IstekAsync(() =>
        {
            var istek = new HttpRequestMessage(yontem, yol);
            if (govde is not null) istek.Content = JsonContent.Create(govde, govde.GetType(), options: Json);
            return istek;
        }, iptal, yenilemeDenenmesin);

        if (cevap.StatusCode == HttpStatusCode.NoContent || typeof(T) == typeof(object))
        {
            return default!;
        }
        return await cevap.Content.ReadFromJsonAsync<T>(Json, iptal)
            ?? throw new ApiHatasi((int)cevap.StatusCode, "Sunucudan boş cevap geldi.", new Dictionary<string, string[]>());
    }

    // Istek her denemede yeniden olusturulur (HttpRequestMessage tekrar gonderilemez).
    private async Task<HttpResponseMessage> IstekAsync(Func<HttpRequestMessage> istekUret, CancellationToken iptal, bool yenilemeDenenmesin)
    {
        if (_apiTabani is null)
        {
            throw new InvalidOperationException("Sunucu adresi ayarlanmadan istek yapildi.");   // bug
        }
        string? kullanilanAnahtar = _oturum?.ErisimAnahtari;
        HttpResponseMessage cevap = await TekIstekAsync(istekUret(), kullanilanAnahtar, iptal);
        if (cevap.StatusCode == HttpStatusCode.Unauthorized && !yenilemeDenenmesin && kullanilanAnahtar is not null)
        {
            cevap.Dispose();
            if (await YenileAsync(kullanilanAnahtar, iptal) is { } yeni)
            {
                cevap = await TekIstekAsync(istekUret(), yeni, iptal);
            }
            else
            {
                OturumDustu?.Invoke();
                throw new ApiHatasi(401, "Oturumunuzun süresi doldu; tekrar giriş yapın.", new Dictionary<string, string[]>());
            }
        }
        if (!cevap.IsSuccessStatusCode)
        {
            using (cevap)
            {
                throw await HataOkuAsync(cevap, iptal);
            }
        }
        return cevap;
    }

    private async Task<HttpResponseMessage> TekIstekAsync(HttpRequestMessage istek, string? erisimAnahtari, CancellationToken iptal)
    {
        using (istek)
        {
            if (istek.RequestUri is { IsAbsoluteUri: false } goreli)
            {
                istek.RequestUri = new Uri(_apiTabani!, goreli);
            }
            if (erisimAnahtari is not null)
            {
                istek.Headers.Authorization = new AuthenticationHeaderValue("Bearer", erisimAnahtari);
            }
            try
            {
                return await _http.SendAsync(istek, iptal);
            }
            catch (HttpRequestException)
            {
                throw new ApiHatasi(0, $"Sunucuya bağlanılamadı ({SunucuAdresi}). Adresi ve internet bağlantınızı kontrol edin.",
                    new Dictionary<string, string[]>());
            }
            catch (TaskCanceledException) when (!iptal.IsCancellationRequested)
            {
                throw new ApiHatasi(0, "Sunucu zamanında cevap vermedi. Biraz sonra tekrar deneyin.", new Dictionary<string, string[]>());
            }
        }
    }

    // Ayni anda birkac istek 401 alirsa: ilki yeniler, digerleri kilidi bekler ve yeni anahtari kullanir.
    private async Task<string?> YenileAsync(string eskiErisimAnahtari, CancellationToken iptal)
    {
        await _yenilemeKilidi.WaitAsync(iptal);
        try
        {
            if (_oturum is null) return null;
            if (_oturum.ErisimAnahtari != eskiErisimAnahtari) return _oturum.ErisimAnahtari;   // baskasi yeniledi
            if (_oturum.YenilemeAnahtari is not { } yenileme) return null;

            using HttpResponseMessage cevap = await TekIstekAsync(new HttpRequestMessage(HttpMethod.Post, "kimlik/oturum-yenileme")
            {
                Content = JsonContent.Create(new OturumYenileIstegi(yenileme), options: Json)
            }, null, iptal);
            if (!cevap.IsSuccessStatusCode)
            {
                _oturum = null;
                return null;
            }
            OturumDto yeni = (await cevap.Content.ReadFromJsonAsync<OturumDto>(Json, iptal))!;
            _oturum = yeni;
            OturumYenilendi?.Invoke(yeni);
            return yeni.ErisimAnahtari;
        }
        finally
        {
            _yenilemeKilidi.Release();
        }
    }

    private static async Task<ApiHatasi> HataOkuAsync(HttpResponseMessage cevap, CancellationToken iptal)
    {
        int durum = (int)cevap.StatusCode;
        try
        {
            ProblemCevabi? p = await cevap.Content.ReadFromJsonAsync<ProblemCevabi>(Json, iptal);
            if (p is not null)
            {
                return new ApiHatasi(durum, p.Detail ?? p.Title ?? $"Sunucu hatası ({durum}).",
                    p.Errors ?? new Dictionary<string, string[]>());
            }
        }
        catch (JsonException)
        {
            // govde JSON degil (proxy/sunucu sayfasi)
        }
        catch (NotSupportedException)
        {
            // icerik turu JSON degil
        }
        return new ApiHatasi(durum, $"Sunucu beklenmeyen bir cevap verdi ({durum}).", new Dictionary<string, string[]>());
    }

    private sealed record ProblemCevabi(string? Title, string? Detail, Dictionary<string, string[]>? Errors);

    public void Dispose()
    {
        _http.Dispose();
        _yenilemeKilidi.Dispose();
    }
}
