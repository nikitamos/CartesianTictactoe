using Microsoft.AspNetCore.SignalR.Client;
using System.Diagnostics.CodeAnalysis;

namespace Client;


/// <summary>
/// A pair of strongly typed SignalR hub and connection.
/// </summary>
public record HubConnectionPair<THubContract>(THubContract Hub, HubConnection Connection) : IAsyncDisposable
{
    public async ValueTask DisposeAsync()
    {
        await Connection.DisposeAsync();
    }
}
