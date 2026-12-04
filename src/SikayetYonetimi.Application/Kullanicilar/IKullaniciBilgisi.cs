namespace SikayetYonetimi.Application.Kullanicilar;

// Kullanicinin iletisim bilgisi (ASP.NET Core Identity'de; uygulamasi Infrastructure'da).
public interface IKullaniciBilgisi
{
    Task<string?> EpostaGetirAsync(Guid kullaniciId, CancellationToken iptal);
}
