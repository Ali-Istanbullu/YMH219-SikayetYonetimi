namespace SikayetYonetimi.Desktop.Platform;

// Pencere boyutu ekrana gore: istenen boyut ekranin calisma alanindan (gorev cubugu haric) buyukse sigdirilir.
// Kucuk ekranda (ornek 1280x720) pencerenin basligi/kapat dugmesi ekran disinda kalmasin.
public static class PencereBoyutu
{
    public static void Sigdir(Form form, Size istenen, Size enAz)
    {
        Rectangle alan = Screen.FromPoint(Cursor.Position).WorkingArea;
        int genislik = Math.Min(istenen.Width, alan.Width - 20);
        int yukseklik = Math.Min(istenen.Height, alan.Height - 20);
        form.MinimumSize = new Size(Math.Min(enAz.Width, genislik), Math.Min(enAz.Height, yukseklik));
        form.Size = new Size(genislik, yukseklik);
        if (istenen.Width > alan.Width || istenen.Height > alan.Height)
        {
            form.WindowState = FormWindowState.Maximized;   // ekran istenenden kucuk: tamamini kullan
        }
    }
}
