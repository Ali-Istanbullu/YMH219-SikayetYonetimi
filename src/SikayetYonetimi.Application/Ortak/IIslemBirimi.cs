namespace SikayetYonetimi.Application.Ortak;

// Unit of Work: bir komutun yaptigi butun degisiklikler tek seferde (tek veritabani islemiyle) kaydedilir;
// biri basarisiz olursa hicbiri kaydedilmez.
public interface IIslemBirimi
{
    Task KaydetAsync(CancellationToken iptal);
}
