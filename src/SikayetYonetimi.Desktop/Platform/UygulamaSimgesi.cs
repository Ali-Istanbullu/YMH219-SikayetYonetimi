namespace SikayetYonetimi.Desktop.Platform;

// Pencerelerin baslik simgesi: exe'ye gomulu uygulama simgesi (assets\sikayetyonetimi.ico, csproj ApplicationIcon).
public static class UygulamaSimgesi
{
    private static readonly Lazy<Icon?> Simge = new(() => Icon.ExtractAssociatedIcon(Application.ExecutablePath));

    public static Icon? Al() => Simge.Value;
}
