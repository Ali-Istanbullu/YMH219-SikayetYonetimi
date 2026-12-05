// ================================================================================
//  SIKAYET YONETIMI API BASLANGIC NOKTASI ("kompozisyon koku")
//  Katmanlar ve servisler burada birbirine baglanir; DI container sadece burada kurulur.
// ================================================================================
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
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
builder.Services.AddAuthorization();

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

WebApplication app = builder.Build();

// ---------- Istek hatti (sira onemli) ----------
app.UseSerilogRequestLogging();    // yol + durum + sure; sorgu dizgesi ve govde LOGLANMAZ. En dista: son durum kodunu gorsun
app.UseExceptionHandler();
app.UseStatusCodePages();          // govdesiz 401/403/404 da ProblemDetails olsun
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
app.UseHttpsRedirection();
app.Use((http, sonraki) =>
{
    http.Response.Headers.XContentTypeOptions = "nosniff";   // ekler tarayicida baska ture "tahmin" edilmesin
    return sonraki(http);
});
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapHub<BildirimHub>(CanliBildirimAdlari.HubAdresi);
app.MapHealthChecks("/saglik");
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                                     // /openapi/v1.json
    app.MapScalarApiReference(o => o.WithTitle("Şikayet Yönetimi API"));   // /scalar
}

// Acilista: migration, roller, ornek departmanlar, kurucu admin.
await VeritabaniHazirlayici.HazirlaAsync(app.Services);

await app.RunAsync();

public partial class Program
{
    // [EnableRateLimiting] icin politika adi.
    internal const string KimlikSiniri = "kimlik";
}
