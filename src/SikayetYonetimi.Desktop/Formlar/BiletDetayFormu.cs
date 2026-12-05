using DevExpress.Utils.MVVM;
using DevExpress.XtraEditors;
using SikayetYonetimi.Contracts.Departmanlar;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Desktop.Core.GorunumModelleri;

namespace SikayetYonetimi.Desktop.Formlar;

// Bilet detayi. Ustte ozet ve sikayet metni; ortada mesajlasma ve gecmis; altta (role gore) cevap, kurumsal dil
// onizlemesi, nihai cozum, aktarma / atama. Kurallar sunucuda; dugmeler ViewModel'in "...Bilir" ozelliklerine gore acilir.
public sealed class BiletDetayFormu : XtraForm
{
    private readonly BiletDetayGorunumModeli _vm;

    public BiletDetayFormu(BiletDetayGorunumModeli vm, Guid sikayetId)
    {
        _vm = vm;
        IconOptions.Icon = Platform.UygulamaSimgesi.Al();
        Text = "Bilet";
        StartPosition = FormStartPosition.CenterParent;
        Platform.PencereBoyutu.Sigdir(this, new Size(1000, 820), new Size(760, 560));

        // ---- ust: ozet + metin ----
        var baslik = new LabelControl { Dock = DockStyle.Top, Padding = new Padding(10, 10, 10, 2), Appearance = { Font = new Font("Segoe UI", 14f) },
            AutoSizeMode = LabelAutoSizeMode.Vertical };
        var ozet = new LabelControl { Dock = DockStyle.Top, Padding = new Padding(10, 0, 10, 6), AutoSizeMode = LabelAutoSizeMode.Vertical };
        var metin = new MemoEdit { Dock = DockStyle.Top, Height = 110, Properties = { ReadOnly = true } };

        // ---- orta: mesajlar | gecmis + ekler ----
        var mesajlar = new ListBoxControl { Dock = DockStyle.Fill, HorizontalScrollbar = true };
        var gecmis = new ListBoxControl { Dock = DockStyle.Fill };
        var ekler = new ListBoxControl { Dock = DockStyle.Fill };
        var ekIndir = new SimpleButton { Text = "Seçili eki indir…", Dock = DockStyle.Bottom };
        var sag = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 200 };
        sag.Panel1.Controls.Add(Grup("Geçmiş", gecmis));
        var ekGrubu = Grup("Ekler", ekler);
        ekGrubu.Controls.Add(ekIndir);
        sag.Panel2.Controls.Add(ekGrubu);
        var orta = new SplitContainerControl { Dock = DockStyle.Fill, SplitterPosition = 600 };
        orta.Panel1.Controls.Add(Grup("Mesajlar", mesajlar));
        orta.Panel2.Controls.Add(sag);

        // ---- alt: islemler ----
        var hata = new LabelControl { Dock = DockStyle.Top, Padding = new Padding(10, 4, 10, 4), AutoSizeMode = LabelAutoSizeMode.Vertical,
            Appearance = { ForeColor = Color.Firebrick } };

        var cevap = new MemoEdit { Dock = DockStyle.Fill };
        var onizleme = new MemoEdit { Dock = DockStyle.Fill, Properties = { ReadOnly = true } };
        var onizlemeKullan = new SimpleButton { Text = "Bu metni kullan" };
        var onizlemeAt = new SimpleButton { Text = "Vazgeç" };
        var onizlemePaneli = new GroupControl { Text = "Kurumsal dil önizlemesi (yapay zekâ)", Dock = DockStyle.Right, Width = 380, Visible = false };
        onizlemePaneli.Controls.Add(onizleme);
        onizlemePaneli.Controls.Add(Satir(onizlemeKullan, onizlemeAt));

        var cevir = new SimpleButton { Text = "Kurumsal dile çevir" };
        var mesajGonder = new SimpleButton { Text = "Mesaj olarak gönder" };
        var nihaiGonder = new SimpleButton { Text = "Nihai çözüm olarak gönder (bileti kapatır)" };
        var cevapPaneli = new GroupControl { Text = "Cevabınız", Dock = DockStyle.Fill };
        cevapPaneli.Controls.Add(cevap);
        cevapPaneli.Controls.Add(onizlemePaneli);
        cevapPaneli.Controls.Add(Satir(cevir, mesajGonder, nihaiGonder));

        var departman = new LookUpEdit { Width = 240, Properties = { DisplayMember = nameof(DepartmanDto.Ad), ValueMember = nameof(DepartmanDto.Id),
            NullText = "Departman seçin", ShowHeader = false, ShowFooter = false } };
        departman.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo(nameof(DepartmanDto.Ad)));
        var sebep = new TextEdit { Width = 320, Properties = { NullValuePrompt = "Aktarma sebebi" } };
        var aktar = new SimpleButton { Text = "Aktar" };
        var ata = new SimpleButton { Text = "Departmana ata" };
        var departmanPaneli = new GroupControl { Text = "Departman", Dock = DockStyle.Bottom, Height = 64 };
        departmanPaneli.Controls.Add(Satir(departman, sebep, aktar, ata));

        var alt = new PanelControl { Dock = DockStyle.Bottom, Height = 280, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        alt.Controls.Add(cevapPaneli);
        alt.Controls.Add(departmanPaneli);
        alt.Controls.Add(hata);

        Controls.Add(orta);
        Controls.Add(alt);
        Controls.Add(metin);
        Controls.Add(ozet);
        Controls.Add(baslik);

        // ---- MVVM baglamalari ----
        var mvvm = new MVVMContext { ContainerControl = this };
        mvvm.SetViewModel(typeof(BiletDetayGorunumModeli), vm);
        var fluent = mvvm.OfType<BiletDetayGorunumModeli>();
        fluent.SetBinding(cevap, e => e.EditValue, x => x.Cevap);
        fluent.SetBinding(onizleme, e => e.EditValue, x => x.KurumsalOnizleme);
        fluent.SetBinding(sebep, e => e.EditValue, x => x.AktarmaSebebi);
        fluent.SetBinding(departman, e => e.EditValue, x => x.SeciliDepartmanId);
        fluent.SetBinding(hata, e => e.Text, x => x.Hata);
        fluent.SetBinding(ozet, e => e.Text, x => x.Ozet);
        fluent.SetTrigger(x => x.KurumsalOnizleme, o => onizlemePaneli.Visible = o is not null);
        fluent.SetTrigger(x => x.Detay, detay =>
        {
            if (detay is null) return;
            Text = $"Bilet — {detay.Baslik}";
            baslik.Text = detay.Baslik;
            metin.Text = detay.Metin;
            mesajlar.DataSource = vm.MesajSatirlari.ToList();
            gecmis.DataSource = vm.GecmisSatirlari.ToList();
            ekler.DataSource = detay.Ekler.ToList();
            ekler.DisplayMember = nameof(EkDto.DosyaAdi);
            if (mesajlar.ItemCount > 0) mesajlar.SelectedIndex = mesajlar.ItemCount - 1;   // en yeni mesaj gorunsun
            cevapPaneli.Enabled = vm.CevapYazabilir;
            departmanPaneli.Visible = vm.AktarabilirMi || vm.AtayabilirMi;
            sebep.Visible = aktar.Visible = vm.AktarabilirMi;
            ata.Visible = vm.AtayabilirMi;
        });
        fluent.SetTrigger(x => x.Departmanlar, liste => departman.Properties.DataSource = liste);
        fluent.SetTrigger(x => x.Mesgul, mesgul => alt.Enabled = !mesgul);

        cevir.Click += async (_, _) => await vm.KurumsalDileCevirAsync();
        onizlemeKullan.Click += (_, _) => vm.OnizlemeyiKullan();
        onizlemeAt.Click += (_, _) => vm.OnizlemeyiAt();
        mesajGonder.Click += async (_, _) => await vm.MesajGonderAsync();
        nihaiGonder.Click += async (_, _) =>
        {
            if (XtraMessageBox.Show(this, "Nihai çözüm gönderilince bilet kapanır ve vatandaşa e-posta gider. Devam edilsin mi?",
                    "Nihai çözüm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                await vm.NihaiCozumGonderAsync();
            }
        };
        aktar.Click += async (_, _) =>
        {
            if (await vm.AktarAsync()) Close();   // bilet artik baska departmanin
        };
        ata.Click += async (_, _) => await vm.DepartmanaAtaAsync();
        ekIndir.Click += async (_, _) => await EkIndirAsync(ekler.SelectedItem as EkDto);
        ekler.DoubleClick += async (_, _) => await EkIndirAsync(ekler.SelectedItem as EkDto);

        Load += async (_, _) => await vm.YukleAsync(sikayetId);
    }

    private async Task EkIndirAsync(EkDto? ek)
    {
        if (ek is null) return;
        using var kaydet = new SaveFileDialog { FileName = ek.DosyaAdi, Title = "Eki kaydet" };
        if (kaydet.ShowDialog(this) != DialogResult.OK) return;
        if (await _vm.EkIndirAsync(ek.Id) is not { } indirilen) return;
        try
        {
            await File.WriteAllBytesAsync(kaydet.FileName, indirilen.Icerik);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            XtraMessageBox.Show(this, $"Dosya kaydedilemedi: {hata.Message}", "Ek", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static GroupControl Grup(string baslik, Control icerik)
    {
        var grup = new GroupControl { Text = baslik, Dock = DockStyle.Fill };
        icerik.Dock = DockStyle.Fill;
        grup.Controls.Add(icerik);
        return grup;
    }

    private static FlowLayoutPanel Satir(params Control[] kontroller)
    {
        var satir = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(4), WrapContents = false };
        satir.Controls.AddRange(kontroller);
        foreach (Control k in kontroller.OfType<SimpleButton>()) k.AutoSize = true;
        return satir;
    }
}
