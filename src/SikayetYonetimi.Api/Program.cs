// ================================================================================
//  SIKAYET YONETIMI API BASLANGIC NOKTASI ("kompozisyon koku")
//  Katmanlar ve servisler burada birbirine baglanir. Adim 2'de: veritabani, kimlik, Controller'lar, SignalR.
// ================================================================================
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
WebApplication app = builder.Build();

app.Run();
