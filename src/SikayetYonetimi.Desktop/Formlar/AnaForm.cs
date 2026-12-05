using DevExpress.LookAndFeel;
using DevExpress.XtraBars.Alerter;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;
using SikayetYonetimi.Contracts.Bildirimler;
using SikayetYonetimi.Desktop.Core.GorunumModelleri;
using SikayetYonetimi.Desktop.Sayfalar;

namespace SikayetYonetimi.Desktop.Formlar;

// Ana pencere: solda menu (role gore), sagda secili sayfa. Canli bildirim kosede gosterilir, tiklaninca bilet acilir;
// acik bilet listesi kendiliginden yenilenir. "Cikis" ile kapanirsa CikisYapildi = true (Program giris ekranina doner).
public sealed class AnaForm : XtraForm
{
    private readonly AnaGorunumModeli _vm;
    private readonly IServiceProvider _servisler;
    private readonly PanelControl _icerik = new() { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
    private readonly AlertControl _uyari = new() { AutoFormDelay = 8000, FormShowingEffect = AlertFormShowingEffect.SlideHorizontal };
    private readonly CancellationTokenSource _kapanis = new();
    private Control? _aktifSayfa;

    public bool CikisYapildi { get; private set; }

    public AnaForm(AnaGorunumModeli vm, IServiceProvider servisler)
    {
        _vm = vm;
        _servisler = servisler;
        IconOptions.Icon = Platform.UygulamaSimgesi.Al();
        Text = vm.Baslik;
        StartPosition = FormStartPosition.CenterScreen;
        Platform.PencereBoyutu.Sigdir(this, new Size(1280, 800), new Size(900, 560));

        var menu = new AccordionControl { Dock = DockStyle.Left, Width = 230 };
        AccordionControlElement Oge(AccordionControlElement grup, string ad, Func<Control> sayfa)
        {
            var oge = new AccordionControlElement(ElementStyle.Item) { Text = ad };
            oge.Click += (_, _) => SayfaAc(sayfa());
            grup.Elements.Add(oge);
            return oge;
        }

        var biletler = new AccordionControlElement(ElementStyle.Group) { Text = "Biletler", Expanded = true };
        AccordionControlElement ilkOge;
        if (vm.AdminMi)
        {
            ilkOge = Oge(biletler, "Yönlendirilmemiş", () => BiletSayfasi(yonlendirilmemis: true));
            Oge(biletler, "Tüm biletler", () => BiletSayfasi(yonlendirilmemis: false));
            var yonetim = new AccordionControlElement(ElementStyle.Group) { Text = "Yönetim", Expanded = true };
            Oge(yonetim, "Departmanlar", () => new DepartmanlarSayfasi(Yeni<DepartmanlarGorunumModeli>()));
            Oge(yonetim, "Çalışanlar", () => new CalisanlarSayfasi(Yeni<CalisanlarGorunumModeli>()));
            Oge(yonetim, "İstatistik", () => new IstatistikSayfasi(Yeni<IstatistikGorunumModeli>()));
            menu.Elements.AddRange([biletler, yonetim]);
        }
        else
        {
            ilkOge = Oge(biletler, "Departmanımın biletleri", () => BiletSayfasi(yonlendirilmemis: false));
            menu.Elements.Add(biletler);
        }

        var hesap = new AccordionControlElement(ElementStyle.Group) { Text = "Hesap", Expanded = true };
        var gorunum = new AccordionControlElement(ElementStyle.Item) { Text = "Görünüm: sistem / açık / koyu" };
        gorunum.Click += (_, _) => GorunumuDegistir();
        var cikis = new AccordionControlElement(ElementStyle.Item) { Text = $"Çıkış ({vm.KullaniciAdi})" };
        cikis.Click += async (_, _) => await CikisAsync();
        hesap.Elements.AddRange([gorunum, cikis]);
        menu.Elements.Add(hesap);

        Controls.Add(_icerik);
        Controls.Add(menu);

        _vm.YeniBildirim += BildirimGoster;
        _uyari.AlertClick += (_, e) =>
        {
            if (e.Info.Tag is Guid sikayetId) BiletAc(sikayetId);
        };

        Shown += async (_, _) =>
        {
            menu.SelectElement(ilkOge);
            SayfaAc(vm.AdminMi ? BiletSayfasi(yonlendirilmemis: true) : BiletSayfasi(yonlendirilmemis: false));
            try
            {
                await _vm.BaslatAsync(_kapanis.Token);
            }
            catch (OperationCanceledException)
            {
                // pencere kapanirken baglanti denemesi iptal edildi
            }
        };
        FormClosing += async (_, _) =>
        {
            _kapanis.Cancel();
            if (!CikisYapildi) await _vm.KapatAsync();   // pencere kapandi: oturum (beni hatirla) kalir
        };
    }

    private T Yeni<T>() where T : notnull => _servisler.GetRequiredService<T>();

    private BiletlerSayfasi BiletSayfasi(bool yonlendirilmemis)
    {
        var vm = new BiletlerGorunumModeli(_servisler.GetRequiredService<Core.Api.ApiIstemcisi>()) { YonlendirilmemisKuyrugu = yonlendirilmemis };
        var sayfa = new BiletlerSayfasi(vm, _vm.AdminMi && !yonlendirilmemis);
        sayfa.BiletSecildi += BiletAc;
        return sayfa;
    }

    private void SayfaAc(Control sayfa)
    {
        _aktifSayfa?.Dispose();
        _icerik.Controls.Clear();
        sayfa.Dock = DockStyle.Fill;
        _icerik.Controls.Add(sayfa);
        _aktifSayfa = sayfa;
    }

    private void BiletAc(Guid sikayetId)
    {
        using var form = new BiletDetayFormu(Yeni<BiletDetayGorunumModeli>(), sikayetId);
        form.ShowDialog(this);
        (_aktifSayfa as BiletlerSayfasi)?.Yenile();
    }

    private void BildirimGoster(SikayetBildirimiDto bildirim, string baslik)
    {
        string oncelik = bildirim.Oncelik == "Yuksek" ? " (Yüksek öncelik)" : "";
        _uyari.Show(this, new AlertInfo(baslik + oncelik, bildirim.Baslik) { Tag = bildirim.SikayetId });
        (_aktifSayfa as BiletlerSayfasi)?.Yenile();
    }

    // Sistem -> acik -> koyu -> sistem. WXI temasi; "sistem" Windows'un acik/koyu ayarini izler.
    private static void GorunumuDegistir()
    {
        if (WindowsFormsSettings.TrackWindowsAppMode == DevExpress.Utils.DefaultBoolean.True)
        {
            WindowsFormsSettings.TrackWindowsAppMode = DevExpress.Utils.DefaultBoolean.False;
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, "Freshness");
        }
        else if (UserLookAndFeel.Default.ActiveSvgPaletteName != "Darkness")
        {
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, "Darkness");
        }
        else
        {
            WindowsFormsSettings.TrackWindowsAppMode = DevExpress.Utils.DefaultBoolean.True;
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);
        }
    }

    private async Task CikisAsync()
    {
        CikisYapildi = true;
        await _vm.CikisYapAsync();
        Close();
    }
}
