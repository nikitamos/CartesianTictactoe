using Contracts;
using Microsoft.AspNetCore.SignalR;
using Server.Services;

namespace Server.Hubs;

public class GameHub(IGameService gameService) : Hub<IGameClient>, IGameHub
{
    public Task<Result<GameCode>> CreateGame()
    {
        return Task.FromResult(Result.Ok(gameService.CreateGame(Context.ConnectionId)));
    }

    public async Task<Result> FindMatch()
    {
        var result = await CreateGame();
        return result.Success ? Result.Ok() : Result.Err(result.UnwrapErr());
    }

    public async Task<Result<GameCode>> JoinByInvitationCode(string invitationCode)
    {
        var code = gameService.GameCodeByInvitation(invitationCode);
        if (code is null) {
            return Result.Err<GameCode>(new ErrorMessage(""));
        }
        var game = gameService.JoinGame(code.GameId, Context.ConnectionId);
        var gameId = code.GameId.ToString();

        await Groups.AddToGroupAsync(game.CrossesConnection, gameId);
        await Groups.AddToGroupAsync(game.NoughtsConnection, gameId);

        await Clients.Client(game.NoughtsConnection).GameCreated(code, Symbol.NOUGHT);
        await Clients.Client(game.CrossesConnection).GameCreated(code, Symbol.CROSS);
        return Result.Ok(code);
    }

    public Task<Result> LeaveGame(GameCode code)
    {
        throw new NotImplementedException();
    }

    public async Task<Result> Move(Move move)
    {
        // TODO: verify that move is valid
        var game = gameService.GetGame(move.Game.GameId);
        await Opponent(game, move.Symbol).OpponentMoved(move);
        return Result.Ok();
    }

    IGameClient Cross(IGame game) => Clients.Client(game.CrossesConnection);
    IGameClient Nought(IGame game) => Clients.Client(game.CrossesConnection);
    IGameClient Opponent(IGame game, Symbol s)
    => s switch {
        Symbol.CROSS => Nought(game),
        Symbol.NOUGHT => Cross(game),
        _=> throw new ArgumentException()
    };
}