using System.Net;
using System.Text;
using System.Text.Json;
using SikayetYonetimi.Contracts.Bildirimler;
using SikayetYonetimi.Contracts.Kimlik;
using SikayetYonetimi.Desktop.Core.Bildirimler;
using SikayetYonetimi.Desktop.Core.Gunluk;
using SikayetYonetimi.Desktop.Core.Oturum;

namespace SikayetYonetimi.UnitTests.Masaustu;

// Sahte API sunucusu: "YONTEM yol" -> cevap. Gelen istekleri (Authorization ve govde dahil) kaydeder.
// Ayni yol icin sirali cevaplar verilebilir (once 401, sonra 200 gibi).
public sealed class SahteSunucu : HttpMessageHandler
{
    private readonly Dictionary<string, Queue<Func<HttpResponseMessage>>> _cevaplar = [];
    private readonly HashSet<string> _sonuKullanildi = [];
    public List<(string Anahtar, string? Yetki, string? Govde)> Istekler { get; } = [];

    // Bir yolun son cevabi kullanildiktan sonra yeni cevap eklenirse eskisi atilir (test ortasinda cevabi degistirmek icin).
    public SahteSunucu Cevap(string yontemVeYol, HttpStatusCode durum, object? govde = null)
    {
        if (_sonuKullanildi.Remove(yontemVeYol))
        {
            _cevaplar.Remove(yontemVeYol);
        }
        if (!_cevaplar.TryGetValue(yontemVeYol, out Queue<Func<HttpResponseMessage>>? kuyruk))
        {
            _cevaplar[yontemVeYol] = kuyruk = new Queue<Func<HttpResponseMessage>>();
        }
        kuyruk.Enqueue(() => new HttpResponseMessage(durum)
        {
            Content = govde is null ? null : new StringContent(JsonSerializer.Serialize(govde, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                Encoding.UTF8, durum >= HttpStatusCode.BadRequest ? "application/problem+json" : "application/json")
        });
        return this;
    }

    public Exception? AgHatasi { get; set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
    {
        if (AgHatasi is not null) throw AgHatasi;
        string anahtar = $"{istek.Method} {istek.RequestUri!.PathAndQuery}";
        string? govde = istek.Content is null ? null : await istek.Content.ReadAsStringAsync(iptal);
        lock (Istekler) Istekler.Add((anahtar, istek.Headers.Authorization?.ToString(), govde));
        await Task.Yield();   // ayni anda gelen isteklerin yarisi gercekci olsun
        lock (_cevaplar)
        {
            if (_cevaplar.TryGetValue(anahtar, out Queue<Func<HttpResponseMessage>>? kuyruk) && kuyruk.Count > 0)
            {
                if (kuyruk.Count > 1) return kuyruk.Dequeue()();
                _sonuKullanildi.Add(anahtar);
                return kuyruk.Peek()();   // son cevap tekrar tekrar verilir
            }
        }
        throw new InvalidOperationException("Sahte sunucuda tanimsiz istek: " + anahtar);
    }

    public static OturumDto Oturum(string erisim, string yenileme, string rol = "Calisan", DateTimeOffset? bitis = null) =>
        new(erisim, bitis ?? DateTimeOffset.UtcNow.AddMinutes(15), yenileme, DateTimeOffset.UtcNow.AddDays(14),
            new KullaniciDto(Guid.NewGuid(), "Mehmet Kaya", "mehmet@ornek.com", rol, rol == "Calisan" ? Guid.NewGuid() : null,
                rol == "Calisan" ? "Teknik Destek" : null));

    public static object Problem(string baslik, string? ayrinti = null, Dictionary<string, string[]>? alanlar = null) =>
        new { title = baslik, detail = ayrinti, errors = alanlar };
}

public sealed class SahteKasa : IOturumKasasi
{
    public KayitliOturum? Kayit { get; set; }
    public KayitliOturum? Oku() => Kayit;
    public void Kaydet(KayitliOturum oturum) => Kayit = oturum;
    public void Sil() => Kayit = null;
}

public sealed class SahteGunlukcu : IGunlukcu
{
    public List<string> Satirlar { get; } = [];
    public void Bilgi(string mesaj) => Satirlar.Add("B " + mesaj);
    public void Uyari(string mesaj) => Satirlar.Add("U " + mesaj);
    public void Hata(Exception hata, string mesaj) => Satirlar.Add("H " + mesaj);
}

public sealed class SahteCanliBildirim : ICanliBildirimIstemcisi
{
    public event Action<SikayetBildirimiDto>? SikayetDustu;
    public event Action<SikayetBildirimiDto>? YonlendirilmemisSikayet;
    public bool Basladi { get; private set; }

    public void DepartmanaDusur(SikayetBildirimiDto b) => SikayetDustu?.Invoke(b);
    public void YonlendirilmemisGonder(SikayetBildirimiDto b) => YonlendirilmemisSikayet?.Invoke(b);
    public Task BaslatAsync(CancellationToken iptal) { Basladi = true; return Task.CompletedTask; }
    public Task DurdurAsync() { Basladi = false; return Task.CompletedTask; }
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
