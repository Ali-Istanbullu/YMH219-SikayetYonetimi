using DevExpress.Utils.MVVM;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SikayetYonetimi.Desktop.Core.GorunumModelleri;
using SikayetYonetimi.Desktop.Core.Ortak;

namespace SikayetYonetimi.Desktop.Sayfalar;

// Bilet listesi (tablo). Cift tiklama ya da Enter bileti acar. Yuksek oncelikli satirlar kalin ve kirmizimsi.
// Durum filtresi; sayfalama (50'ser). Yonlendirilmemis kuyrugunda filtre sabit.
public sealed class BiletlerSayfasi : XtraUserControl
{
    private readonly BiletlerGorunumModeli _vm;
    private readonly GridView _gorunum;

    public event Action<Guid>? BiletSecildi;

    public BiletlerSayfasi(BiletlerGorunumModeli vm, bool departmanSutunu)
    {
        _vm = vm;
        var ust = new PanelControl { Dock = DockStyle.Top, Height = 48, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        var baslik = new LabelControl
        {
            Text = vm.YonlendirilmemisKuyrugu ? "Yönlendirilmemiş şikayetler" : "Biletler",
            Appearance = { Font = new Font("Segoe UI", 14f) }, Location = new Point(8, 10)
        };
        var durum = new ComboBoxEdit { Location = new Point(320, 12), Width = 220, Visible = !vm.YonlendirilmemisKuyrugu };
        durum.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        durum.Properties.Items.AddRange(new object[]
        {
            new DurumSecenegi(null, "Bütün durumlar"),
            new DurumSecenegi(SikayetDurumlari.Departmanda, SikayetDurumlari.Ad(SikayetDurumlari.Departmanda)),
            new DurumSecenegi(SikayetDurumlari.Yonlendirilmemis, SikayetDurumlari.Ad(SikayetDurumlari.Yonlendirilmemis)),
            new DurumSecenegi(SikayetDurumlari.OtoCozumBekliyor, SikayetDurumlari.Ad(SikayetDurumlari.OtoCozumBekliyor)),
            new DurumSecenegi(SikayetDurumlari.Cozuldu, SikayetDurumlari.Ad(SikayetDurumlari.Cozuldu))
        });
        durum.SelectedIndex = 0;
        var yenile = new SimpleButton { Text = "Yenile", Location = new Point(550, 11), Width = 90 };
        var onceki = new SimpleButton { Text = "‹ Önceki", Location = new Point(660, 11), Width = 90 };
        var sonraki = new SimpleButton { Text = "Sonraki ›", Location = new Point(755, 11), Width = 90 };
        var sayfaBilgisi = new LabelControl { Location = new Point(860, 16) };
        ust.Controls.AddRange([baslik, durum, yenile, onceki, sonraki, sayfaBilgisi]);

        var hata = new LabelControl { Dock = DockStyle.Bottom, Padding = new Padding(8), Appearance = { ForeColor = Color.Firebrick } };
        // Sutunlar acikca tanimlanir (PopulateColumns bos listede sutun olusturmayabiliyor; gorunen her sey burada).
        var tablo = new GridControl { Dock = DockStyle.Fill };
        _gorunum = new GridView(tablo)
        {
            OptionsBehavior = { Editable = false, ReadOnly = true },
            OptionsView = { ShowGroupPanel = false, ShowIndicator = false },
            OptionsCustomization = { AllowSort = false }   // siralama sunucuda (oncelik, sonra tarih)
        };
        tablo.MainView = _gorunum;
        _gorunum.Columns.AddVisible(nameof(BiletSatiri.Baslik), "Başlık").Width = 420;
        _gorunum.Columns.AddVisible(nameof(BiletSatiri.Durum), "Durum");
        _gorunum.Columns.AddVisible(nameof(BiletSatiri.Oncelik), "Öncelik");
        if (departmanSutunu) _gorunum.Columns.AddVisible(nameof(BiletSatiri.Departman), "Departman");
        foreach ((string alan, string ad) in new[] { (nameof(BiletSatiri.Olusturma), "Oluşturma"), (nameof(BiletSatiri.Cozum), "Çözüm") })
        {
            var sutun = _gorunum.Columns.AddVisible(alan, ad);
            sutun.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            sutun.DisplayFormat.FormatString = "g";
        }
        tablo.DataSource = vm.Biletler;
        Font? kalin = null;   // her satirda yeni Font olusturulmasin (GDI nesnesi)
        Disposed += (_, _) => kalin?.Dispose();
        _gorunum.RowStyle += (_, e) =>
        {
            if (e.RowHandle >= 0 && _gorunum.GetRow(e.RowHandle) is BiletSatiri { YuksekOncelik: true })
            {
                e.Appearance.Font = kalin ??= new Font(e.Appearance.Font, FontStyle.Bold);
                e.Appearance.ForeColor = Color.Firebrick;
            }
        };
        _gorunum.DoubleClick += (_, _) => Sec();
        _gorunum.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) Sec(); };

        Controls.Add(tablo);
        Controls.Add(hata);
        Controls.Add(ust);

        var mvvm = new MVVMContext { ContainerControl = this };
        mvvm.SetViewModel(typeof(BiletlerGorunumModeli), vm);
        var fluent = mvvm.OfType<BiletlerGorunumModeli>();
        fluent.SetBinding(sayfaBilgisi, e => e.Text, x => x.SayfaBilgisi);
        fluent.SetBinding(hata, e => e.Text, x => x.Hata);
        fluent.SetTrigger(x => x.Mesgul, mesgul => { yenile.Enabled = onceki.Enabled = sonraki.Enabled = !mesgul; });

        durum.SelectedIndexChanged += async (_, _) =>
        {
            vm.DurumFiltresi = (durum.SelectedItem as DurumSecenegi)?.Deger;
            await vm.YukleAsync();
        };
        yenile.Click += async (_, _) => await vm.YukleAsync();
        onceki.Click += async (_, _) => await vm.OncekiSayfaAsync();
        sonraki.Click += async (_, _) => await vm.SonrakiSayfaAsync();
        Load += async (_, _) => await vm.YukleAsync();
    }

    public async void Yenile() => await _vm.YukleAsync();   // bildirim geldiginde ya da bilet kapaninca

    private void Sec()
    {
        if (_gorunum.GetFocusedRow() is BiletSatiri satir) BiletSecildi?.Invoke(satir.Id);
    }

    private sealed record DurumSecenegi(string? Deger, string Ad)
    {
        public override string ToString() => Ad;
    }
}
