using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SikayetYonetimi.Infrastructure.Kimlik;

namespace SikayetYonetimi.Api.Bildirimler;

// Calisan ve adminlerin canli bildirim kanali (sadece sunucudan istemciye; istemcinin cagirdigi metot yok).
// Baglaninca gruba girer: calisan kendi departmaninin grubuna, admin "adminler" grubuna. Grup JWT'deki talepten:
// istemci baska departmanin grubuna giremez. Departmani degisen calisan yeniden baglaninca yeni grubuna girer.
[Authorize(Roles = Roller.Calisan + "," + Roller.Admin)]
internal sealed class BildirimHub : Hub
{
    public const string AdminGrubu = "adminler";

    public static string DepartmanGrubu(Guid departmanId) => $"departman-{departmanId}";

    public override async Task OnConnectedAsync()
    {
        if (Context.User!.IsInRole(Roller.Admin))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, AdminGrubu);
        }
        else if (Context.User.FindFirst(OzelTalepler.Departman)?.Value is { } departman)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, DepartmanGrubu(Guid.Parse(departman)));
        }
        await base.OnConnectedAsync();
    }
}
