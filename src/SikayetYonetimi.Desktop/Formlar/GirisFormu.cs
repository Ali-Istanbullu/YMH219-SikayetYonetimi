using DevExpress.Utils.MVVM;
using DevExpress.XtraEditors;
using SikayetYonetimi.Desktop.Core.GorunumModelleri;

namespace SikayetYonetimi.Desktop.Formlar;

// Giris ekrani: sunucu adresi, e-posta, sifre, "Beni hatirla". Veriler ViewModel'e DevExpress MVVMContext ile bagli.
// Basarili giriste DialogResult.OK ile kapanir.
public sealed class GirisFormu : XtraForm
{
    private readonly GirisGorunumModeli _vm;
    private readonly SimpleButton _giris = new() { Text = "Giriş yap", Dock = DockStyle.Fill };
    private readonly LabelControl _hata = new()
    {
        Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.Vertical,
        Appearance = { ForeColor = Color.Firebrick, TextOptions = { WordWrap = DevExpress.Utils.WordWrap.Wrap } }
    };

    public GirisFormu(GirisGorunumModeli vm)
    {
        _vm = vm;
        IconOptions.Icon = Platform.UygulamaSimgesi.Al();
        Text = "Şikayet Yönetimi — Giriş";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(420, 330);

        var sunucu = new TextEdit();
        var eposta = new TextEdit();
        var sifre = new TextEdit { Properties = { UseSystemPasswordChar = true } };
        var beniHatirla = new CheckEdit { Text = "Beni hatırla (bu bilgisayarda 14 gün)", Dock = DockStyle.Fill };

        var tablo = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 1, RowCount = 9 };
        foreach ((string etiket, Control kontrol) in new (string, Control)[] { ("Sunucu adresi", sunucu), ("E-posta", eposta), ("Şifre", sifre) })
        {
            tablo.Controls.Add(new LabelControl { Text = etiket, Padding = new Padding(0, 6, 0, 2) });
            kontrol.Dock = DockStyle.Fill;
            tablo.Controls.Add(kontrol);
        }
        tablo.Controls.Add(beniHatirla);
        tablo.Controls.Add(_hata);
        tablo.Controls.Add(_giris);
        tablo.RowStyles.Clear();
        for (int i = 0; i < 7; i++) tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        Controls.Add(tablo);
        AcceptButton = _giris;

        // MVVM baglamalari (iki yonlu): kutulara yazilan ViewModel'e, ViewModel'deki degisiklik kutulara.
        var mvvm = new MVVMContext { ContainerControl = this };
        mvvm.SetViewModel(typeof(GirisGorunumModeli), vm);
        var fluent = mvvm.OfType<GirisGorunumModeli>();
        fluent.SetBinding(sunucu, e => e.EditValue, x => x.SunucuAdresi);
        fluent.SetBinding(eposta, e => e.EditValue, x => x.Eposta);
        fluent.SetBinding(sifre, e => e.EditValue, x => x.Sifre);
        fluent.SetBinding(beniHatirla, e => e.Checked, x => x.BeniHatirla);
        fluent.SetBinding(_hata, e => e.Text, x => x.Hata);
        fluent.SetTrigger(x => x.Mesgul, mesgul =>
        {
            _giris.Enabled = !mesgul;
            _giris.Text = mesgul ? "Giriş yapılıyor…" : "Giriş yap";
        });

        _giris.Click += async (_, _) =>
        {
            if (await _vm.GirisYapAsync())
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        };
        Shown += (_, _) => (string.IsNullOrEmpty(vm.Eposta) ? eposta : sifre).Focus();
    }
}
