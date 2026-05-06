using Microsoft.AspNetCore.SignalR;
using System.Text.RegularExpressions;

namespace EcoBite.Hubs
{
    public class DonationHub : Hub
    {
        public void JoinLocationGroup(string cityName)
        {
            Groups.AddToGroupAsync(Context.ConnectionId, cityName).Wait();
        }
    }
}
