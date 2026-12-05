using System.ComponentModel;
using System.Runtime.CompilerServices;
using SikayetYonetimi.Desktop.Core.Api;

namespace SikayetYonetimi.Desktop.Core.GorunumModelleri;

// ViewModel'lerin tabani: degisiklik bildirimi (DevExpress MVVMContext baglamalari bunu dinler), mesgul ve hata durumu.
// Islemler CalistirAsync ile: API hatasi (beklenen) Hata'ya yazilir ve ekranda gosterilir; bug yutulmaz.
public abstract class GorunumModeli : INotifyPropertyChanged
{
    private bool _mesgul;
    private string? _hata;

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool Mesgul
    {
        get => _mesgul;
        private set => Ayarla(ref _mesgul, value);
    }

    public string? Hata
    {
        get => _hata;
        protected set => Ayarla(ref _hata, value);
    }

    protected bool Ayarla<T>(ref T alan, T deger, [CallerMemberName] string ad = "")
    {
        if (EqualityComparer<T>.Default.Equals(alan, deger)) return false;
        alan = deger;
        Degisti(ad);
        return true;
    }

    protected void Degisti(string ad) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(ad));

    // true: islem basarili. Ayni anda iki islem baslatilmaz (cift tiklama).
    protected async Task<bool> CalistirAsync(Func<Task> islem)
    {
        if (Mesgul) return false;
        Mesgul = true;
        Hata = null;
        try
        {
            await islem();
            return true;
        }
        catch (ApiHatasi hata)
        {
            Hata = hata.TumMesajlar;
            return false;
        }
        finally
        {
            Mesgul = false;
        }
    }
}
