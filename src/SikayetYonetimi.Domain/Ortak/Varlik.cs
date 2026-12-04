namespace SikayetYonetimi.Domain.Ortak;

// Butun varliklarin ortak tabani (kalitim): her varligin degismeyen bir kimligi vardir.
// Kimlik Guid v7: zamana gore sirali uretilir, veritabani indeksinde rastgele Guid'den daha verimli.
// Iki varlik ayni turde ve ayni kimlikteyse ayni kayit sayilir (esitlik kimlikle).
public abstract class Varlik : IEquatable<Varlik>
{
    protected Varlik()
    {
        Id = Guid.CreateVersion7();
    }

    public Guid Id { get; private set; }

    public bool Equals(Varlik? diger) =>
        diger is not null && diger.GetType() == GetType() && diger.Id == Id;

    public override bool Equals(object? obj) => Equals(obj as Varlik);

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);
}
