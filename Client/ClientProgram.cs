using Client;
using Contracts;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.AspNetCore.SignalR.Client;
using System.Diagnostics.CodeAnalysis;
using TypedSignalR.Client;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.Services.AddOptions<ServerConfig>().BindConfiguration("Server");
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// builder.Services.AddSignalR();
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddSignalRHubProxy(c => c.CreateHubProxy<IChatHub>());
builder.Services.AddSignalRHubProxy(c => c.CreateHubProxy<IGameHub>());

await builder.Build().RunAsync();

// DIRTY HACK: for some reason, TypedSignalR's source generators do not
// analyze Razor files. Thus client registration methods which are referenced
// in components are never generated. Such methods should be referenced here,
// otherwise a runtime error may occur.
#pragma warning disable CS8321, CS8625
static void GenerateClientsHelper(HubConnection conn)
{
    conn.Register<IChatClient>(null);
    conn.Register<IGameClient>(null);
}
#pragma warning restore