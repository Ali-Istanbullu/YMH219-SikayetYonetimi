using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SikayetYonetimi.Application.Sikayetler;
using SikayetYonetimi.Contracts.Ortak;
using SikayetYonetimi.Contracts.Sikayetler;
using SikayetYonetimi.Domain.Sikayetler;
using SikayetYonetimi.Infrastructure.Kimlik;

namespace SikayetYonetimi.Api.Controllers;

/// <summary>Sikayetler (biletler). Kim neyi gorur: vatandas kendininkini, calisan kendi departmanininkini, admin hepsini.</summary>
/// <remarks>Rol kontrolu burada ilk kapi; sahiplik/departman kontrolu Application'da. Baskasinin sikayeti 404.</remarks>
[ApiController]
[Route("api/v1/sikayetler")]
[Authorize]
[Produces("application/json")]
public sealed class SikayetlerController(ISender mediator) : ControllerBase
{
    // Ek: dosya 5 MB + multipart zarfi icin pay. Asil 5 MB siniri Application'da (fazlasi okunmaz).
    private const long EkIstekSiniri = 6 * 1024 * 1024;

    /// <summary>Sayfali liste (yeniden eskiye). Filtre: durum, departman.</summary>
    [HttpGet]
    [ProducesResponseType<SayfaDto<SikayetOzetiDto>>(StatusCodes.Status200OK)]
    public Task<SayfaDto<SikayetOzetiDto>> Listele([FromQuery] SikayetDurumu? durum, [FromQuery] Guid? departmanId,
        [FromQuery] int sayfa = 1, [FromQuery] int sayfaBoyutu = 20, CancellationToken iptal = default) =>
        mediator.Send(new SikayetlerSorgusu(durum, departmanId, sayfa, sayfaBoyutu), iptal);

    /// <summary>Yeni sikayet. AnalizId verilirse onaylanan yapay zeka sonucu kullanilir; yoksa Yonlendirilmemis kuyruguna.</summary>
    [HttpPost]
    [Authorize(Roles = Roller.Vatandas)]
    [ProducesResponseType<OlusturulanKayitDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Olustur(SikayetOlusturIstegi istek, CancellationToken iptal)
    {
        Guid id = await mediator.Send(new SikayetOlusturKomutu(istek.Baslik, istek.Metin, istek.AnalizId), iptal);
        return CreatedAtAction(nameof(Detay), new { id }, new OlusturulanKayitDto(id));
    }

    /// <summary>Sikayet detayi: mesajlar, ekler, hareket gecmisi.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<SikayetDetayDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<SikayetDetayDto> Detay(Guid id, CancellationToken iptal) => mediator.Send(new SikayetDetaySorgusu(id), iptal);

    /// <summary>Vatandasin otomatik cozume cevabi: Cozdu = kapanir, Cozmedi = departmana gider.</summary>
    [HttpPost("{id:guid}/oto-cozum-cevabi")]
    [Authorize(Roles = Roller.Vatandas)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> OtoCozumCevapla(Guid id, OtoCozumCevabiIstegi istek, CancellationToken iptal)
    {
        await mediator.Send(new OtoCozumCevaplaKomutu(id, istek.Cozdu), iptal);
        return NoContent();
    }

    /// <summary>Bilet altina mesaj (vatandas ya da departman calisani).</summary>
    [HttpPost("{id:guid}/mesajlar")]
    [Authorize(Roles = Roller.Vatandas + "," + Roller.Calisan)]
    [ProducesResponseType<MesajDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> MesajYaz(Guid id, MesajIstegi istek, CancellationToken iptal)
    {
        MesajDto mesaj = await mediator.Send(new MesajYazKomutu(id, istek.Metin), iptal);
        return CreatedAtAction(nameof(Detay), new { id }, mesaj);
    }

    /// <summary>Nihai cozum: bilet kapanir, vatandasa mail gider.</summary>
    [HttpPost("{id:guid}/nihai-cozum")]
    [Authorize(Roles = Roller.Calisan)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> NihaiCozumYaz(Guid id, NihaiCozumIstegi istek, CancellationToken iptal)
    {
        await mediator.Send(new NihaiCozumYazKomutu(id, istek.Metin), iptal);
        return NoContent();
    }

    /// <summary>Calisan bileti sebep yazarak baska departmana aktarir (gecmiste gorunur).</summary>
    [HttpPost("{id:guid}/aktarim")]
    [Authorize(Roles = Roller.Calisan)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Aktar(Guid id, AktarmaIstegi istek, CancellationToken iptal)
    {
        await mediator.Send(new AktarKomutu(id, istek.YeniDepartmanId, istek.Sebep), iptal);
        return NoContent();
    }

    /// <summary>Admin bileti bir departmana atar (Yonlendirilmemis kuyrugu).</summary>
    [HttpPut("{id:guid}/departman")]
    [Authorize(Roles = Roller.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DepartmanaAta(Guid id, DepartmanAtamaIstegi istek, CancellationToken iptal)
    {
        await mediator.Send(new DepartmanaAtaKomutu(id, istek.DepartmanId), iptal);
        return NoContent();
    }

    /// <summary>Ek yukle (multipart, alan adi "dosya"): JPEG/PNG/WebP/PDF, en cok 5 MB, sikayet basina 3.</summary>
    /// <remarks>Tur dosya adindan degil iceriginden (dosya imzasi) anlasilir.</remarks>
    [HttpPost("{id:guid}/ekler")]
    [Authorize(Roles = Roller.Vatandas)]
    [RequestSizeLimit(EkIstekSiniri)]
    [RequestFormLimits(MultipartBodyLengthLimit = EkIstekSiniri)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<EkDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> EkYukle(Guid id, IFormFile dosya, CancellationToken iptal)
    {
        await using Stream icerik = dosya.OpenReadStream();
        EkDto ek = await mediator.Send(new EkYukleKomutu(id, dosya.FileName, icerik), iptal);
        return CreatedAtAction(nameof(EkIndir), new { id, ekId = ek.Id }, ek);
    }

    /// <summary>Eki indir (her zaman indirme olarak; tarayicida sayfa gibi acilmaz).</summary>
    [HttpGet("{id:guid}/ekler/{ekId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EkIndir(Guid id, Guid ekId, CancellationToken iptal)
    {
        IndirilenEk ek = await mediator.Send(new EkIndirSorgusu(id, ekId), iptal);
        return File(ek.Icerik, ek.IcerikTuru, ek.DosyaAdi);   // akis cevap bitince kapatilir
    }
}
