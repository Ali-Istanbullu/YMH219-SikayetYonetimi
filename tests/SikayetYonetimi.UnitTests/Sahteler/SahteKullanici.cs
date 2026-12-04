using SikayetYonetimi.Application.Ortak;

namespace SikayetYonetimi.UnitTests.Sahteler;

// Istegi yapan kullanici; test icinde rol degistirilebilir (once vatandas sikayet acar, sonra calisan cevaplar).
public sealed class SahteKullanici : IKullaniciBaglami
{
    public Guid KullaniciId { get; set; } = Guid.CreateVersion7();
    public KullaniciRolu Rol { get; set; } = KullaniciRolu.Vatandas;
    public Guid? DepartmanId { get; set; }

    public void Ol(Guid id, KullaniciRolu rol, Guid? departmanId = null)
    {
        KullaniciId = id;
        Rol = rol;
        DepartmanId = departmanId;
    }
}
