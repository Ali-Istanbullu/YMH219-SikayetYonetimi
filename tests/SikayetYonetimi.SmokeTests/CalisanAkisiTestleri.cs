using System.Net;
using System.Net.Http.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.SignalR.Client;
using SikayetYonetimi.Contracts.Bildirimler;
using SikayetYonetimi.Contracts.Departmanlar;
using SikayetYonetimi.Contracts.Kimlik;
using SikayetYonetimi.Contracts.Ortak;
using SikayetYonetimi.Contracts.Sikayetler;

namespace SikayetYonetimi.SmokeTests;

[TestClass]
public sealed class CalisanAkisiTestleri
{
    private static readonly TimeSpan BildirimSuresi = TimeSpan.FromSeconds(10);

    // Admin calisan acar -> calisan mailden sifresini belirler -> vatandasin AI'siz sikayeti adminlere canli duser ->
    // admin departmana atar -> o departmanin calisanina canli duser -> calisan mesaj + nihai cozum -> vatandasa mail.
    [TestMethod]
    public async Task Calisan_acma_canli_bildirim_ve_nihai_cozum()
    {
        (HttpClient admin, OturumDto adminOturum) = await Ortam.Api.GirisYapAsync(ApiFabrikasi.AdminEposta, ApiFabrikasi.AdminSifre);
        DepartmanDto departman = (await admin.GetFromJsonAsync<List<DepartmanDto>>("/api/v1/departmanlar"))!
            .Single(d => d.Ad == "Teknik Destek");

        string calisanEposta = Kontrol.YeniEposta("calisan");
        HttpResponseMessage acma = await admin.PostAsJsonAsync("/api/v1/calisanlar", new CalisanOlusturIstegi("Mehmet Kaya", calisanEposta, departman.Id));
        Assert.AreEqual(HttpStatusCode.Created, acma.StatusCode, await acma.Content.ReadAsStringAsync());
        Assert.IsFalse((await acma.Content.ReadFromJsonAsync<CalisanDto>())!.SifreBelirlendi);

        (Guid calisanId, string kod) = Posta.BaglantiCoz(await Ortam.Posta.BekleAsync(calisanEposta, "şifrenizi belirleyin"));
        await Kontrol.BasariliAsync(await Ortam.Api.Istemci().PostAsJsonAsync("/api/v1/kimlik/sifre",
            new SifreBelirleIstegi(calisanId, kod, "Calisan.Sifre1")));
        (HttpClient calisan, OturumDto calisanOturum) = await Ortam.Api.GirisYapAsync(calisanEposta, "Calisan.Sifre1");
        Assert.AreEqual(departman.Id, calisanOturum.Kullanici.DepartmanId);

        // Canli bildirim kanallari.
        Channel<SikayetBildirimiDto> adminKutusu = Channel.CreateUnbounded<SikayetBildirimiDto>();
        Channel<SikayetBildirimiDto> calisanKutusu = Channel.CreateUnbounded<SikayetBildirimiDto>();
        await using HubConnection adminHub = Ortam.Api.HubBaglantisi(adminOturum.ErisimAnahtari);
        await using HubConnection calisanHub = Ortam.Api.HubBaglantisi(calisanOturum.ErisimAnahtari);
        adminHub.On<SikayetBildirimiDto>(CanliBildirimAdlari.YonlendirilmemisSikayet, b => adminKutusu.Writer.TryWrite(b));
        calisanHub.On<SikayetBildirimiDto>(CanliBildirimAdlari.SikayetDustu, b => calisanKutusu.Writer.TryWrite(b));
        await adminHub.StartAsync();
        await calisanHub.StartAsync();

        (string vatandasEposta, _) = await Yardimci.VatandasAcAsync();
        (HttpClient vatandas, _) = await Ortam.Api.GirisYapAsync(vatandasEposta, Yardimci.VatandasSifresi);
        HttpResponseMessage olustur = await vatandas.PostAsJsonAsync("/api/v1/sikayetler",
            new SikayetOlusturIstegi("İnternet kesiliyor", "Üç gündür internetim sık sık kesiliyor.", null));
        Guid sikayetId = (await olustur.Content.ReadFromJsonAsync<OlusturulanKayitDto>())!.Id;

        Assert.AreEqual(sikayetId, (await BekleAsync(adminKutusu, sikayetId)).SikayetId);

        // Calisan, departmanina dusmeden goremez (404).
        await Kontrol.ProblemAsync(await calisan.GetAsync($"/api/v1/sikayetler/{sikayetId}"), HttpStatusCode.NotFound);

        await Kontrol.BasariliAsync(await admin.PutAsJsonAsync($"/api/v1/sikayetler/{sikayetId}/departman", new DepartmanAtamaIstegi(departman.Id)));
        Assert.AreEqual(sikayetId, (await BekleAsync(calisanKutusu, sikayetId)).SikayetId);

        HttpResponseMessage mesaj = await calisan.PostAsJsonAsync($"/api/v1/sikayetler/{sikayetId}/mesajlar", new MesajIstegi("Hattınızı kontrol ediyoruz."));
        Assert.AreEqual(HttpStatusCode.Created, mesaj.StatusCode, await mesaj.Content.ReadAsStringAsync());
        await Kontrol.ProblemAsync(await calisan.PostAsJsonAsync("/api/v1/kurumsal-dil-cevirileri", new KurumsalDilIstegi("tamam bakariz")),
            HttpStatusCode.ServiceUnavailable);
        await Kontrol.BasariliAsync(await calisan.PostAsJsonAsync($"/api/v1/sikayetler/{sikayetId}/nihai-cozum",
            new NihaiCozumIstegi("Hattınızdaki arıza giderildi.")));

        string cozumMaili = await Ortam.Posta.BekleAsync(vatandasEposta, "çözüldü");
        StringAssert.Contains(cozumMaili, "Hattınızdaki arıza giderildi.");
        SikayetDetayDto detay = (await vatandas.GetFromJsonAsync<SikayetDetayDto>($"/api/v1/sikayetler/{sikayetId}"))!;
        Assert.AreEqual("Cozuldu", detay.Durum);
        Assert.HasCount(2, detay.Mesajlar);
    }

    private static async Task<SikayetBildirimiDto> BekleAsync(Channel<SikayetBildirimiDto> kutu, Guid sikayetId)
    {
        using var zaman = new CancellationTokenSource(BildirimSuresi);
        await foreach (SikayetBildirimiDto bildirim in kutu.Reader.ReadAllAsync(zaman.Token))
        {
            if (bildirim.SikayetId == sikayetId)
            {
                return bildirim;
            }
        }
        throw new AssertFailedException("Bildirim gelmedi.");
    }
}
