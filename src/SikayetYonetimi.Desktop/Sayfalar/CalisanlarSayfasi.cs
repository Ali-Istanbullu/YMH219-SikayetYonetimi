using DevExpress.Utils.MVVM;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SikayetYonetimi.Contracts.Departmanlar;
using SikayetYonetimi.Contracts.Kimlik;
using SikayetYonetimi.Desktop.Core.GorunumModelleri;

namespace SikayetYonetimi.Desktop.Sayfalar;

// Admin: calisanlar. Yeni calisana sifre belirleme baglantisi maile gider. Departman degistirme ve pasiflestirme.
public sealed class CalisanlarSayfasi : XtraUserControl
{
    private readonly CalisanlarGorunumModeli _vm;

    public CalisanlarSayfasi(CalisanlarGorunumModeli vm)
    {
        _vm = vm;
        var tablo = new GridControl { Dock = DockStyle.Fill };
        var gorunum = new GridView(tablo) { OptionsBehavior = { Editable = false }, OptionsView = { ShowGroupPanel = false } };
        tablo.MainView = gorunum;
        foreach ((string alan, string ad) in new[]
                 {
                     (nameof(CalisanDto.AdSoyad), "Ad soyad"), (nameof(CalisanDto.Eposta), "E-posta"), (nameof(CalisanDto.DepartmanAdi), "Departman"),
                     (nameof(CalisanDto.Aktif), "Aktif"), (nameof(CalisanDto.SifreBelirlendi), "Şifresini belirledi")
                 })
        {
            gorunum.Columns.AddVisible(alan, ad);
        }
        tablo.DataSource = vm.Calisanlar;

        // AutoSize: sabit genislikte yazi kirpiliyordu.
        var ekle = new SimpleButton { Text = "Yeni çalışan…", AutoSize = true };
        var duzenle = new SimpleButton { Text = "Departman / aktiflik…", AutoSize = true };
        var hata = new LabelControl { Appearance = { ForeColor = Color.Firebrick }, AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 600 };
        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6) };
        ust.Controls.AddRange([ekle, duzenle, hata]);
        Controls.Add(tablo);
        Controls.Add(ust);

        var mvvm = new MVVMContext { ContainerControl = this };
        mvvm.SetViewModel(typeof(CalisanlarGorunumModeli), vm);
        var fluent = mvvm.OfType<CalisanlarGorunumModeli>();
        fluent.SetBinding(hata, e => e.Text, x => x.Hata);
        fluent.SetTrigger(x => x.Mesgul, mesgul => ust.Enabled = !mesgul);

        ekle.Click += async (_, _) => await YeniCalisanAsync();
        duzenle.Click += async (_, _) =>
        {
            if (gorunum.GetFocusedRow() is CalisanDto c) await DuzenleAsync(c);
        };
        Load += async (_, _) => await vm.YukleAsync();
    }

    private async Task YeniCalisanAsync()
    {
        using var form = new KucukForm("Yeni çalışan");
        TextEdit ad = form.Metin("Ad soyad");
        TextEdit eposta = form.Metin("E-posta");
        LookUpEdit departman = form.Departman(_vm.Departmanlar, null);
        form.Bilgi("Çalışana şifresini belirlemesi için e-posta gönderilir.");
        if (form.ShowDialog(this) != DialogResult.OK) return;
        if (await _vm.OlusturAsync(ad.Text, eposta.Text, departman.EditValue as Guid?))
        {
            XtraMessageBox.Show(this, $"{eposta.Text} adresine şifre belirleme bağlantısı gönderildi.", "Yeni çalışan",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private async Task DuzenleAsync(CalisanDto calisan)
    {
        using var form = new KucukForm($"{calisan.AdSoyad}");
        LookUpEdit departman = form.Departman(_vm.Departmanlar, calisan.DepartmanId);
        var aktif = new CheckEdit { Text = "Aktif (pasif çalışan giriş yapamaz)", Checked = calisan.Aktif, Dock = DockStyle.Top };
        form.Ekle(aktif);
        form.Bilgi("Departmanı değişen ya da pasifleşen çalışanın açık oturumları kapatılır.");
        if (form.ShowDialog(this) != DialogResult.OK || departman.EditValue is not Guid departmanId) return;
        await _vm.GuncelleAsync(calisan.Id, departmanId, aktif.Checked);
    }

    // Iki alanlik kucuk diyalog (alanlar ustten alta eklenir).
    private sealed class KucukForm : XtraForm
    {
        private readonly FlowLayoutPanel _alanlar = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(12), WrapContents = false };

        public KucukForm(string baslik)
        {
            Text = baslik;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(420, 300);
            var tamam = new SimpleButton { Text = "Kaydet", DialogResult = DialogResult.OK };
            var iptal = new SimpleButton { Text = "Vazgeç", DialogResult = DialogResult.Cancel };
            var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
            dugmeler.Controls.AddRange([iptal, tamam]);
            Controls.Add(_alanlar);
            Controls.Add(dugmeler);
            AcceptButton = tamam;
            CancelButton = iptal;
        }

        public TextEdit Metin(string etiket)
        {
            Ekle(new LabelControl { Text = etiket });
            var kutu = new TextEdit { Width = 380 };
            Ekle(kutu);
            return kutu;
        }

        public LookUpEdit Departman(List<DepartmanDto> departmanlar, Guid? secili)
        {
            Ekle(new LabelControl { Text = "Departman" });
            var kutu = new LookUpEdit
            {
                Width = 380, EditValue = secili,
                Properties = { DataSource = departmanlar, DisplayMember = nameof(DepartmanDto.Ad), ValueMember = nameof(DepartmanDto.Id),
                    NullText = "Departman seçin", ShowHeader = false, ShowFooter = false }
            };
            kutu.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(DepartmanDto.Ad)));
            Ekle(kutu);
            return kutu;
        }

        public void Bilgi(string metin) => Ekle(new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 380,
            Appearance = { ForeColor = Color.Gray } });

        public void Ekle(Control kontrol) => _alanlar.Controls.Add(kontrol);
    }
}
