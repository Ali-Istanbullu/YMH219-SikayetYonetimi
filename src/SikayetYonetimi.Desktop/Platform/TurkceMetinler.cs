using DevExpress.XtraEditors.Controls;

namespace SikayetYonetimi.Desktop.Platform;

// DevExpress'in kendi pencerelerindeki metinler (mesaj kutusu dugmeleri, tarih secici) varsayilan olarak Ingilizce.
// Turkce dil paketi yerine sadece uygulamanin kullandigi metinler cevrilir; gerisi DevExpress'in varsayilani kalir.
internal sealed class TurkceMetinler : Localizer
{
    public static void Kur() => Active = new TurkceMetinler();

    public override string GetLocalizedString(StringId id) => id switch
    {
        StringId.XtraMessageBoxYesButtonText => "Evet",
        StringId.XtraMessageBoxNoButtonText => "Hayır",
        StringId.XtraMessageBoxOkButtonText => "Tamam",
        StringId.XtraMessageBoxCancelButtonText => "İptal",
        StringId.XtraMessageBoxAbortButtonText => "Durdur",
        StringId.XtraMessageBoxRetryButtonText => "Yeniden dene",
        StringId.XtraMessageBoxIgnoreButtonText => "Yoksay",
        StringId.DateEditToday => "Bugün",
        StringId.DateEditClear => "Temizle",
        _ => base.GetLocalizedString(id)
    };
}
