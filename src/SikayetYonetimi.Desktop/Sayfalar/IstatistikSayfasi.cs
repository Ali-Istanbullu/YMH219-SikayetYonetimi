using System.Diagnostics;
using DevExpress.Utils.MVVM;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using SikayetYonetimi.Contracts.Istatistik;
using SikayetYonetimi.Desktop.Core.GorunumModelleri;

namespace SikayetYonetimi.Desktop.Sayfalar;

// Admin istatistigi: departman basina acik/cozulen (cubuk), cozumlerin otomatik/calisan dagilimi (pasta),
// departman basina ortalama cozum suresi (tablo); ustte tarih aralikli PDF rapor indirme.
public sealed class IstatistikSayfasi : XtraUserControl
{
    public IstatistikSayfasi(IstatistikGorunumModeli vm)
    {
        var ozet = new LabelControl { Dock = DockStyle.Top, Padding = new Padding(10), AutoSizeMode = LabelAutoSizeMode.Vertical,
            Appearance = { Font = new Font("Segoe UI", 11f) } };
        var hata = new LabelControl { Dock = DockStyle.Top, Padding = new Padding(10, 0, 10, 0), Appearance = { ForeColor = Color.Firebrick } };
        var yenile = new SimpleButton { Text = "Yenile", Dock = DockStyle.Top };

        // ---- PDF rapor satiri: donem secilir, sunucu PDF'i uretir, kullanici kaydedecegi yeri secer ----
        var raporSatiri = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6, 4, 6, 4) };
        var baslangic = new DateEdit { Width = 120, EditValue = vm.RaporBaslangic };
        var bitis = new DateEdit { Width = 120, EditValue = vm.RaporBitis };
        var raporIndir = new SimpleButton { Text = "PDF rapor indir", AutoSize = true };
        raporSatiri.Controls.AddRange([
            new LabelControl { Text = "Rapor dönemi:", Padding = new Padding(0, 6, 4, 0) }, baslangic,
            new LabelControl { Text = "–", Padding = new Padding(4, 6, 4, 0) }, bitis, raporIndir]);
        baslangic.EditValueChanged += (_, _) => { if (baslangic.EditValue is DateTime t) vm.RaporBaslangic = t; };
        bitis.EditValueChanged += (_, _) => { if (bitis.EditValue is DateTime t) vm.RaporBitis = t; };
        raporIndir.Click += async (_, _) =>
        {
            using var kaydet = new SaveFileDialog { FileName = vm.RaporDosyaAdi, Filter = "PDF dosyası (*.pdf)|*.pdf", Title = "Raporu kaydet" };
            if (kaydet.ShowDialog(this) != DialogResult.OK || await vm.RaporIndirAsync() is not { } pdf) return;
            try
            {
                await File.WriteAllBytesAsync(kaydet.FileName, pdf);
            }
            catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
            {
                XtraMessageBox.Show(this, $"Dosya kaydedilemedi: {hata.Message}", "Rapor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (XtraMessageBox.Show(this, "Rapor kaydedildi. Şimdi açılsın mı?", "Rapor", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) == DialogResult.Yes)
            {
                Process.Start(new ProcessStartInfo(kaydet.FileName) { UseShellExecute = true });
            }
        };

        var cubuk = new ChartControl { Dock = DockStyle.Fill };
        var acik = new Series("Açık", ViewType.Bar);
        var cozulen = new Series("Çözülen", ViewType.Bar);
        cubuk.Series.AddRange([acik, cozulen]);
        cubuk.Titles.Add(new ChartTitle { Text = "Departman başına şikayetler" });
        cubuk.Legend.Visibility = DevExpress.Utils.DefaultBoolean.True;

        var pasta = new ChartControl { Dock = DockStyle.Right, Width = 380 };
        // Gosterge yuzde yerine adi gostersin ("%0,00" iki kez gorunuyordu).
        var dagilim = new Series("Çözümler", ViewType.Pie) { LabelsVisibility = DevExpress.Utils.DefaultBoolean.True, LegendTextPattern = "{A}" };
        pasta.Series.Add(dagilim);
        pasta.Titles.Add(new ChartTitle { Text = "Çözülenler: otomatik / çalışan" });

        var sureler = new DevExpress.XtraGrid.GridControl { Dock = DockStyle.Bottom, Height = 200 };
        var sureGorunumu = new DevExpress.XtraGrid.Views.Grid.GridView(sureler)
        {
            OptionsBehavior = { Editable = false }, OptionsView = { ShowGroupPanel = false }
        };
        sureler.MainView = sureGorunumu;
        // Sutunlar elle: otomatik olusunca basliklar ozellik adlari oluyordu ("Acik", "Cozulen").
        foreach ((string alan, string baslik) in new[]
                 {
                     ("Departman", "Departman"), ("Acik", "Açık"), ("Cozulen", "Çözülen"),
                     ("OrtalamaCozumSaati", "Ort. çözüm süresi (saat)")
                 })
        {
            sureGorunumu.Columns.AddVisible(alan, baslik);
        }

        Controls.Add(cubuk);
        Controls.Add(pasta);
        Controls.Add(sureler);
        Controls.Add(yenile);
        Controls.Add(raporSatiri);
        Controls.Add(hata);
        Controls.Add(ozet);

        var mvvm = new MVVMContext { ContainerControl = this };
        mvvm.SetViewModel(typeof(IstatistikGorunumModeli), vm);
        var fluent = mvvm.OfType<IstatistikGorunumModeli>();
        fluent.SetBinding(ozet, e => e.Text, x => x.Ozet);
        fluent.SetBinding(hata, e => e.Text, x => x.Hata);
        fluent.SetTrigger(x => x.Istatistik, istatistik =>
        {
            if (istatistik is null) return;
            acik.Points.Clear();
            cozulen.Points.Clear();
            foreach (DepartmanIstatistigiDto d in istatistik.Departmanlar)
            {
                acik.Points.Add(new SeriesPoint(d.DepartmanAdi, d.Acik));
                cozulen.Points.Add(new SeriesPoint(d.DepartmanAdi, d.Cozulen));
            }
            TamSayiEkseni(cubuk, vm.EksenAdimi);
            dagilim.Points.Clear();
            foreach ((string ad, int adet) in vm.CozumDagilimi)
            {
                dagilim.Points.Add(new SeriesPoint(ad, adet));
            }
            sureler.DataSource = istatistik.Departmanlar
                .Select(d => new { Departman = d.DepartmanAdi, Acik = d.Acik, Cozulen = d.Cozulen,
                    OrtalamaCozumSaati = d.OrtalamaCozumSaati?.ToString("0.#") ?? "—" })
                .ToList();
        });
        yenile.Click += async (_, _) => await vm.YukleAsync();
        Load += async (_, _) => await vm.YukleAsync();
    }

    // Sikayet sayisi tam sayidir: eksen 0,3 / 0,6 gibi ondalik adim atmasin.
    private static void TamSayiEkseni(ChartControl grafik, int adim)
    {
        if (grafik.Diagram is not XYDiagram diyagram) return;
        NumericScaleOptions olcek = diyagram.AxisY.NumericScaleOptions;
        olcek.AutoGrid = false;
        olcek.GridAlignment = NumericGridAlignment.Ones;
        olcek.GridSpacing = adim;
    }
}
