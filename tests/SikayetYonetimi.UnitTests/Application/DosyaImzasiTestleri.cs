using SikayetYonetimi.Application.Dosyalar;

namespace SikayetYonetimi.UnitTests.Application;

[TestClass]
public sealed class DosyaImzasiTestleri
{
    public static readonly byte[] Pdf = "%PDF-1.7\n%test"u8.ToArray();
    public static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];
    public static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1];
    public static readonly byte[] Webp = [.. "RIFF"u8, 0, 0, 0, 0, .. "WEBP"u8];
    public static readonly byte[] Exe = [0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0, 4, 0, 0, 0];

    [TestMethod]
    public void BilinenTurler()
    {
        Assert.AreEqual("application/pdf", DosyaImzasi.IcerikTurunuBul(Pdf));
        Assert.AreEqual("image/png", DosyaImzasi.IcerikTurunuBul(Png));
        Assert.AreEqual("image/jpeg", DosyaImzasi.IcerikTurunuBul(Jpeg));
        Assert.AreEqual("image/webp", DosyaImzasi.IcerikTurunuBul(Webp));
    }

    [TestMethod]
    public void ExeVeKisaDosya_Taninmaz()
    {
        Assert.IsNull(DosyaImzasi.IcerikTurunuBul(Exe));
        Assert.IsNull(DosyaImzasi.IcerikTurunuBul([0xFF]));
        Assert.IsNull(DosyaImzasi.IcerikTurunuBul([]));
    }
}
