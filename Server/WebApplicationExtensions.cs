using Contracts;
using Microsoft.AspNetCore.SignalR;

namespace Server;

static class WebApplicationExtensions
{
    extension(WebApplication app)
    {
        public void MapHub<THubContract, THubImplementation>()
        where THubImplementation : Hub, THubContract
        {
            var path = HubContract.GetPath<THubContract>();
            app.MapHub<THubImplementation>(path);
        }
    }
}
