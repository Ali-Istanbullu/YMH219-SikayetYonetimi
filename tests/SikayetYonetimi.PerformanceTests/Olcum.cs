using System.Diagnostics;

namespace SikayetYonetimi.PerformanceTests;

// Bir islemi N kez olcer; medyan, p95 ve en yavasi (ms) verir. Ilk cagrilar isinma (JIT, baglanti havuzu) icin atilir.
internal sealed record Olcum(string Ad, double Medyan, double P95, double EnYavas, int Sayi)
{
    public override string ToString() =>
        $"{Ad}: medyan {Medyan:F1} ms, p95 {P95:F1} ms, en yavas {EnYavas:F1} ms ({Sayi} istek)";

    public static async Task<Olcum> YapAsync(string ad, int sayi, Func<int, Task> islem, int isinma = 3)
    {
        for (int i = 0; i < isinma; i++)
        {
            await islem(-1 - i);
        }
        var sureler = new double[sayi];
        for (int i = 0; i < sayi; i++)
        {
            long baslangic = Stopwatch.GetTimestamp();
            await islem(i);
            sureler[i] = Stopwatch.GetElapsedTime(baslangic).TotalMilliseconds;
        }
        Array.Sort(sureler);
        return new Olcum(ad, Yuzdelik(sureler, 0.50), Yuzdelik(sureler, 0.95), sureler[^1], sayi);
    }

    private static double Yuzdelik(double[] sirali, double oran) =>
        sirali[Math.Clamp((int)Math.Ceiling(oran * sirali.Length) - 1, 0, sirali.Length - 1)];
}
