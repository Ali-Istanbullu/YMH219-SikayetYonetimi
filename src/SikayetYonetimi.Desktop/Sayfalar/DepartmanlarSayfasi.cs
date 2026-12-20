using DevExpress.Utils.MVVM;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SikayetYonetimi.Contracts.Departmanlar;
using SikayetYonetimi.Desktop.Core.GorunumModelleri;

namespace SikayetYonetimi.Desktop.Sayfalar;

// Admin: departmanlar. Ekle, adini degistir, pasiflestir/aktiflestir (silme yok).
public sealed class DepartmanlarSayfasi : XtraUserControl
{
    public DepartmanlarSayfasi(DepartmanlarGorunumModeli vm)
    {
        var tablo = new GridControl { Dock = DockStyle.Fill };
        var gorunum = new GridView(tablo) { OptionsBehavior = { Editable = false }, OptionsView = { ShowGroupPanel = false } };
        tablo.MainView = gorunum;
        gorunum.Columns.AddVisible(nameof(DepartmanDto.Ad), "Departman");
        gorunum.Columns.AddVisible(nameof(DepartmanDto.Aktif), "Aktif");
        tablo.DataSource = vm.Departmanlar;

        // AutoSize: sabit genislikte yazi kirpiliyordu.
        var ekle = new SimpleButton { Text = "Yeni departman…", AutoSize = true };
        var adDegistir = new SimpleButton { Text = "Adını değiştir…", AutoSize = true };
        var aktiflik = new SimpleButton { Text = "Pasifleştir / aktifleştir", AutoSize = true };
        var hata = new LabelControl { Appearance = { ForeColor = Color.Firebrick }, AutoSizeMode = LabelAutoSizeMode.Vertical, Width = 500 };
        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6) };
        ust.Controls.AddRange([ekle, adDegistir, aktiflik, hata]);
        Controls.Add(tablo);
        Controls.Add(ust);

        var mvvm = new MVVMContext { ContainerControl = this };
        mvvm.SetViewModel(typeof(DepartmanlarGorunumModeli), vm);
        var fluent = mvvm.OfType<DepartmanlarGorunumModeli>();
        fluent.SetBinding(hata, e => e.Text, x => x.Hata);
        fluent.SetTrigger(x => x.Mesgul, mesgul => ust.Enabled = !mesgul);

        DepartmanDto? Secili() => gorunum.GetFocusedRow() as DepartmanDto;
        ekle.Click += async (_, _) =>
        {
            if (XtraInputBox.Show("Departman adı:", "Yeni departman", "") is { } ad) await vm.EkleAsync(ad);
        };
        adDegistir.Click += async (_, _) =>
        {
            if (Secili() is not { } d) return;
            if (XtraInputBox.Show("Yeni ad:", "Departman adı", d.Ad) is { } ad) await vm.GuncelleAsync(d.Id, ad, d.Aktif);
        };
        aktiflik.Click += async (_, _) =>
        {
            if (Secili() is not { } d) return;
            string soru = d.Aktif
                ? $"'{d.Ad}' pasifleştirilsin mi? Pasif departmana yeni şikayet ve çalışan atanamaz; mevcut biletler kalır."
                : $"'{d.Ad}' yeniden aktifleştirilsin mi?";
            if (XtraMessageBox.Show(soru, "Departman", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                await vm.GuncelleAsync(d.Id, d.Ad, !d.Aktif);
            }
        };
        Load += async (_, _) => await vm.YukleAsync();
    }
}
