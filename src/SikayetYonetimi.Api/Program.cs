// ================================================================================
//  SIKAYET YONETIMI API BASLANGIC NOKTASI ("kompozisyon koku")
//  Katmanlar ve servisler burada birbirine baglanir; DI container sadece burada kurulur.
// ================================================================================
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Serilog;
using SikayetYonetimi.Api.Bildirimler;
using SikayetYonetimi.Api.Hatalar;
using SikayetYonetimi.Api.Kimlik;
using SikayetYonetimi.Application;
using SikayetYonetimi.Application.Bildirimler;
using SikayetYonetimi.Application.Ortak;
using SikayetYonetimi.Contracts.Bildirimler;
using SikayetYonetimi.Infrastructure;
using SikayetYonetimi.Infrastructure.Kimlik;
using SikayetYonetimi.Infrastructure.Tohumlama;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// ---------- Log (Serilog) ----------
// Gunluk dosya; 30 gunden eskiler silinir. Toplam 100 MB: dosya basina en cok 10 MB (asarsa yeni dosya), en fazla 10
// dosya tutulur. Ayrintilar appsettings "Serilog" bolumunden (seviye vb.); dosya ayarlari burada sabit.
string logKlasoru = Path.GetFullPath(builder.Configuration["Loglama:Klasor"] ?? "sunucu-verisi/loglar", AppContext.BaseDirectory);
builder.Services.AddSerilog((servisler, log) => log
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(servisler)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(Path.Combine(logKlasoru, "api-.log"),
        rollingInterval: RollingInterval.Day,
        fileSizeLimitBytes: 10 * 1024 * 1024,
        rollOnFileSizeLimit: true,
        retainedFileCountLimit: 10,
        retainedFileTimeLimit: TimeSpan.FromDays(30),
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}"));

// ---------- Katmanlar ----------
builder.Services.UygulamaKatmaniniEkle();
builder.Services.AltyapiKatmaniniEkle(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IKullaniciBaglami, HttpKullaniciBaglami>();
builder.Services.AddSingleton<ICanliBildirim, SignalRCanliBildirim>();

// ---------- Kimlik dogrulama (JWT) ----------
// Imza anahtari Infrastructure'in JwtAyarlari'ndan (tek kaynak; uretici ve dogrulayici ayni ayari okur).
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtAyarlari>>((o, ayarlar) =>
    {
        JwtAyarlari jwt = ayarlar.Value;
        o.MapInboundClaims = false;   // "sub", "role" adlari oldugu gibi kalsin
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Yayinci,
            ValidAudience = jwt.Hedef,
            IssuerSigningKey = JwtUretici.Anahtar(jwt),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            NameClaimType = "name",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromSeconds(30)
        };
        // SignalR WebSocket'inde Authorization basligi gonderilemez: anahtar sorgu dizgesinde gelir (sadece hub adresi).
        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = baglam =>
            {
                if (baglam.Request.Path.StartsWithSegments(CanliBildirimAdlari.HubAdresi)
                    && baglam.Request.Query["access_token"] is [{ } anahtar])
                {
                    baglam.Token = anahtar;
                }
                return Task.CompletedTask;
            }
        };
    });
// Varsayilan: GIRIS GEREKIR. Bir uca [Authorize] yazmayi unutmak onu herkese acmaz; herkese acik olanlar (giris, kayit,
// saglik, web sayfalari) acikca [AllowAnonymous] / AllowAnonymous() ile isaretlenir.
builder.Services.AddAuthorization(o => o.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
    .RequireAuthenticatedUser().Build());

// Istek govdesi en fazla 1 MB (ek yukleme ucu kendi sinirini 6 MB olarak acar): buyuk govdeyle sunucuyu yorma olmasin.
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 1024 * 1024);

// ---------- CORS: sadece React sitesi ----------
// Cerez (yenileme anahtari) gonderebilmesi icin AllowCredentials; bu yuzden "her kaynak" (*) KULLANILAMAZ.
string webAdresi = (builder.Configuration[$"{WebAyarlari.Bolum}:AdresTabani"] ?? new WebAyarlari().AdresTabani).TrimEnd('/');
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(webAdresi)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

// ---------- Istek siniri ----------
// Giris yapmamis kimlik uclari (giris, kayit, sifre sifirlama ...): IP basina dakikada 10 istek (ayar:
// IstekSiniri:KimlikDakikada). Kaba kuvvete karsi hesap kilidinin (5 hata, 15 dk) onunde ilk kalkan; mail
// bombardimanini da onler.
int kimlikDakikada = builder.Configuration.GetValue("IstekSiniri:KimlikDakikada", 10);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    // Butun istekler: IP basina dakikada 300 (normal kullanimin cok ustu; otomatik tarama/yuk saldirisini keser,
    // ucretsiz sunucunun kotasini korur). Kimlik uclari ayrica asagidaki siki sinira tabi.
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue("IstekSiniri:GenelDakikada", 300),
            Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy(Program.KimlikSiniri, http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = kimlikDakikada, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.OnRejected = async (baglam, iptal) =>
    {
        var problemler = baglam.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problemler.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = baglam.HttpContext,
            ProblemDetails = { Status = 429, Title = "Çok fazla istek", Detail = "Çok fazla deneme yaptınız; bir dakika sonra tekrar deneyin." }
        });
    };
});

// ---------- Controller'lar, hatalar, SignalR, OpenAPI ----------
builder.Services.AddControllers(o => TurkceModelMesajlari.Uygula(o.ModelBindingMessageProvider))
    // Sayilar sadece sayi olarak kabul edilir ("5" metni degil). OpenAPI belgesi de sayilari tek tur yazar; web'in
    // urettigi tipler "number | string" olmaz.
    .AddJsonOptions(o => o.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);   // OpenAPI bunu okur
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = baglam => TurkceModelMesajlari.BaslikVer(baglam.ProblemDetails));
builder.Services.AddExceptionHandler<HataYakalayici>();
builder.Services.AddSignalR();
builder.Services.AddOpenApi(o => o.AddDocumentTransformer<JwtBelgeDuzenleyici>());
builder.Services.AddHealthChecks();

// ---------- Vekil sunucu (Render vb.) ----------
// Sunucuda istek once vekilden gecer: gercek istemci IP'si ve https bilgisi X-Forwarded-* basliklarinda gelir. Sadece
// ayar acikken (Sunucu:VekilArkasinda=true) okunur; yoksa herkes baslik uydurup istek sinirini atlatabilirdi. En sagdaki
// (vekilin kendi ekledigi) kayit kullanilir, istemcinin uydurdugu soldaki kayitlar degil.
bool vekilArkasinda = builder.Configuration.GetValue("Sunucu:VekilArkasinda", false);
if (vekilArkasinda)
{
    // Kapsayicinin kendi https portu yok (TLS'i vekil yapar): http gelen istek https'in standart portuna yonlendirilir.
    builder.Services.AddHttpsRedirection(o => o.HttpsPort = 443);
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.ForwardLimit = 1;
        o.KnownIPNetworks.Clear();   // vekilin IP'si sabit degil (bulut); ayar zaten sadece vekil arkasinda acilir
        o.KnownProxies.Clear();
    });
}

WebApplication app = builder.Build();

// ---------- Istek hatti (sira onemli) ----------
if (vekilArkasinda)
{
    app.UseForwardedHeaders();     // en basta: sonraki her sey (log, https, istek siniri) gercek bilgiyi gorsun
}
app.UseSerilogRequestLogging();    // yol + durum + sure; sorgu dizgesi ve govde LOGLANMAZ. En dista: son durum kodunu gorsun
app.UseExceptionHandler();
app.UseStatusCodePages();          // govdesiz 401/403/404 da ProblemDetails olsun
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
// http -> https. Saglik ucu haric: sunucunun (Render) saglik denetimi kapsayiciya dogrudan http ile gelir.
app.UseWhen(http => !http.Request.Path.StartsWithSegments("/saglik"), dal => dal.UseHttpsRedirection());
bool gelistirme = app.Environment.IsDevelopment();
app.Use((http, sonraki) =>
{
    var basliklar = http.Response.Headers;
    basliklar.XContentTypeOptions = "nosniff";   // ekler tarayicida baska ture "tahmin" edilmesin
    basliklar.XFrameOptions = "DENY";            // site baska sayfaya cerceve icinde gomulemez (tiklama tuzagi)
    basliklar["Referrer-Policy"] = "no-referrer";   // maildeki baglantinin kodu baska siteye "geldigi adres" olarak gitmesin
    if (!gelistirme)
    {
        // Web sitesi sadece kendi adresinden kod/veri yukler: XSS olsa bile disariya veri gonderilemez. MUI stilleri
        // calisma aninda <style> ekledigi icin style-src 'unsafe-inline'. (Gelistirmede Scalar dis kaynak kullanir.)
        basliklar.ContentSecurityPolicy = "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; " +
            "img-src 'self' data: blob:; font-src 'self' data:; connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
    }
    return sonraki(http);
});

// ---------- Web sitesi (React derlemesi wwwroot'ta; Docker imajinda) ----------
// wwwroot yoksa (gelistirmede web Vite'tan gelir) bos saglayici: sayfa adresleri 404.
// Adinda ozet (hash) olan /assets dosyalari degismez: 1 yil onbellek. index.html her seferinde sorulur (yeni surum gelsin).
IFileProvider webDosyalari = Directory.Exists(app.Environment.WebRootPath)
    ? new PhysicalFileProvider(app.Environment.WebRootPath)
    : new NullFileProvider();
app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = webDosyalari });   // "/" -> index.html
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = webDosyalari,
    OnPrepareResponse = baglam =>
    {
        baglam.Context.Response.Headers.CacheControl = baglam.Context.Request.Path.StartsWithSegments("/assets")
            ? "public, max-age=31536000, immutable"
            : "no-cache";
    }
});
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapHub<BildirimHub>(CanliBildirimAdlari.HubAdresi);
app.MapHealthChecks("/saglik").AllowAnonymous();   // sadece "Healthy" yazar, bilgi sizdirmaz
// Sayfa adresleri (/sikayetler/..., maildeki /eposta-dogrula ...) sunucuda dosya degil: web uygulamasi (index.html) doner,
// adresi React yorumlar. API, hub ve sistem adresleri haric: bilinmeyen API adresi yine 404 ProblemDetails.
// Uzantili adresler (olmayan .js, .png ...) web sayfasina dusmez, 404 kalir (nonfile).
app.MapFallbackToFile("{*yol:nonfile:regex(^(?!api/|hub/|saglik|openapi|scalar).*$)}", "index.html",
    new StaticFileOptions { FileProvider = webDosyalari, OnPrepareResponse = b => b.Context.Response.Headers.CacheControl = "no-cache" })
    .AllowAnonymous();   // web sayfasinin kendisi herkese acik; veriler API'de girisle korunur
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();                    // /openapi/v1.json
    app.MapScalarApiReference(o => o.WithTitle("Şikayet Yönetimi API")).AllowAnonymous();   // /scalar
}

// Acilista: migration, roller, ornek departmanlar, kurucu admin.
await VeritabaniHazirlayici.HazirlaAsync(app.Services);

await app.RunAsync();

public partial class Program
{
    // [EnableRateLimiting] icin politika adi.
    internal const string KimlikSiniri = "kimlik";
}
