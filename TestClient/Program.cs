using Contracts;
using Microsoft.AspNetCore.SignalR.Client;
using System.Numerics;
using TypedSignalR.Client;

var c1 = new HubConnectionBuilder().WithUrl("http://localhost:5110/Game/Lobby").Build();
await c1.StartAsync();
var c2 = new HubConnectionBuilder().WithUrl("http://localhost:5110/Game/Lobby").Build();
await c2.StartAsync();

var hub1 = c1.CreateHubProxy<IGameHub>();
var hub2 = c2.CreateHubProxy<IGameHub>();

var _1 = c1.Register<IGameClient>(new Receiver("1", hub1));
var _2 = c2.Register<IGameClient>(new Receiver("2", hub2));

var code = (await hub1.CreateGame()).Unwrap();
Console.WriteLine(code);
(await hub2.JoinByInvitationCode(code.InviteCode)).Unwrap();

await Task.Delay(10000);

class Receiver : IGameClient
{
    private readonly string self;
    private readonly IGameHub hub;
    int x = -100, y = -100;
    GameCode gc;
    Symbol sym;

    public Receiver(string self, IGameHub hub)
    {
        Console.WriteLine($"{self}: initialized");
        this.self = self;
        this.hub = hub;
    }


    public async Task GameCreated(GameCode code, Symbol ownSymbol)
    {
        sym = ownSymbol;
        gc = code;
        Console.WriteLine($"[{self} {sym}] game created: {code} {ownSymbol}");
        if (ownSymbol == Symbol.CROSS) {
            x = 1;
            y = 1;
            await Task.Delay(800);
            await hub.Move(new(sym, new(0, 0), gc!));
        } else {
            x = 1;
            y = 0;
        }
    }

    public async Task OpponentLeft(GameCode code)
    {
        Console.WriteLine($"[{self}] Opponent left: {code}");
    }

    public async Task OpponentMoved(Move move)
    {
        Console.WriteLine($"[{self} {sym}] ({x}|{y}) Opponent moved: {move.Cell} ;; {gc}");
        if (x <= 9 && y <= 9) {
            await hub.Move(new(sym, new(x, y), gc!));
        }
        x += 1;
        y += 1;
    }
}