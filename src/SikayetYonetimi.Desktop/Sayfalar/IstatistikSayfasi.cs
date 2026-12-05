using DevExpress.Utils.MVVM;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using SikayetYonetimi.Contracts.Istatistik;
using SikayetYonetimi.Desktop.Core.GorunumModelleri;

namespace SikayetYonetimi.Desktop.Sayfalar;

// Admin istatistigi: departman basina acik/cozulen (cubuk), cozumlerin otomatik/calisan dagilimi (pasta),
// departman basina ortalama cozum suresi (tablo).
public sealed class IstatistikSayfasi : XtraUserControl
{
    public IstatistikSayfasi(IstatistikGorunumModeli vm)
    {
        var ozet = new LabelControl { Dock = DockStyle.Top, Padding = new Padding(10), AutoSizeMode = LabelAutoSizeMode.Vertical,
            Appearance = { Font = new Font("Segoe UI", 11f) } };
        var hata = new LabelControl { Dock = DockStyle.Top, Padding = new Padding(10, 0, 10, 0), Appearance = { ForeColor = Color.Firebrick } };
        var yenile = new SimpleButton { Text = "Yenile", Dock = DockStyle.Top };

        var cubuk = new ChartControl { Dock = DockStyle.Fill };
        var acik = new Series("Açık", ViewType.Bar);
        var cozulen = new Series("Çözülen", ViewType.Bar);
        cubuk.Series.AddRange([acik, cozulen]);
        cubuk.Titles.Add(new ChartTitle { Text = "Departman başına şikayetler" });
        cubuk.Legend.Visibility = DevExpress.Utils.DefaultBoolean.True;

        var pasta = new ChartControl { Dock = DockStyle.Right, Width = 380 };
        var dagilim = new Series("Çözümler", ViewType.Pie) { LabelsVisibility = DevExpress.Utils.DefaultBoolean.True };
        pasta.Series.Add(dagilim);
        pasta.Titles.Add(new ChartTitle { Text = "Çözülenler: otomatik / çalışan" });

        var sureler = new DevExpress.XtraGrid.GridControl { Dock = DockStyle.Bottom, Height = 200 };
        var sureGorunumu = new DevExpress.XtraGrid.Views.Grid.GridView(sureler)
        {
            OptionsBehavior = { Editable = false }, OptionsView = { ShowGroupPanel = false }
        };
        sureler.MainView = sureGorunumu;

        Controls.Add(cubuk);
        Controls.Add(pasta);
        Controls.Add(sureler);
        Controls.Add(yenile);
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
}
