using DevExpress.XtraEditors;
using SikayetYonetimi.Desktop.Core.Gunluk;

namespace SikayetYonetimi.Desktop.Platform;

// Uygulamanin "son savunma hatti": kodumuzdaki (bug) ve gozden kacan hatalar buraya duser.
// DI'dan gelmez: DI kurulmadan ONCE devreye girmeli. Gunlukcu hazir olunca GunlukcuyuAta ile verilir.
public sealed class GenelHataYakalayici
{
    public const string Baslik = "Şikayet Yönetimi";
    private const string GenelMesaj =
        "Beklenmeyen bir hata oluştu. Ayrıntı log dosyasına yazıldı.\n" +
        "Sorun sürerse uygulamayı kapatıp yeniden açın.";

    private IGunlukcu? _gunlukcu;
    private bool _ekrandaGosterildi;   // mesaj kutusu en fazla bir kez; sonrakiler sadece loga

    public void Kur()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Bildir(e.ExceptionObject as Exception ?? new InvalidOperationException("Bilinmeyen hata"));

        if (DerlemeModu.HataAyiklamaMi)
        {
            // Debug: arayuz hatalari YAKALANMAZ, debugger hatanin oldugu satirda durur.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            return;
        }

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Bildir(e.Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Bildir(e.Exception);
            e.SetObserved();
        };
    }

    public void GunlukcuyuAta(IGunlukcu gunlukcu) => _gunlukcu = gunlukcu;

    private void Bildir(Exception hata)
    {
        try
        {
            _gunlukcu?.Hata(hata, "Yakalanmamis hata (bug).");
            if (!_ekrandaGosterildi)
            {
                _ekrandaGosterildi = true;
                XtraMessageBox.Show(GenelMesaj, Baslik, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        catch
        {
            // son savunma hattinda da exception disari cikmaz.
        }
    }
}
