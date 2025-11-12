// Vị trí: Hubs/DashboardHub.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace Masaofashion.Hubs
{
    [Authorize(Roles = "Admin")]
    public class DashboardHub : Hub
    {
        public override Task OnConnectedAsync() => base.OnConnectedAsync();
    }
}
