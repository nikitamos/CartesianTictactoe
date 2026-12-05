using Contracts;
using Microsoft.AspNetCore.SignalR;
using Server.Services;

namespace Server.Hubs;

public class GameHub(IGameService gameService, ILogger<GameHub> logger) : Hub<IGameClient>, IGameHub
{
    public async Task<Result<GameCode>> CreateAnyGame()
    {
        if (gameService.CreateOrJoinGame(Context.ConnectionId, out var game)) {
            if (game is null) {
                logger.LogWarning("Failed to join existing game");
                return Result.Err<GameCode>(new ErrorMessage("Failed to join game"));
            }
            logger.LogDebug("Starting game with two players");
            return await StartGame(game);
        } else {
            logger.LogDebug("New game created");
            return Result.Ok(game.Code);
        }
    }

    public async Task<Result<GameCode>> CreateGame()
    {
        var code = gameService.CreateGameWithInvitation(Context.ConnectionId);
        return Result.Ok(code);
    }

    async Task<Result<GameCode>> StartGame(IGame game)
    {
        var gameId = game.Code.GameId.ToString();

        await Groups.AddToGroupAsync(game.CrossesConnection, gameId);
        await Groups.AddToGroupAsync(game.NoughtsConnection, gameId);

        await Clients.Client(game.NoughtsConnection).GameCreated(game.Code, Symbol.NOUGHT);
        await Clients.Client(game.CrossesConnection).GameCreated(game.Code, Symbol.CROSS);
        logger.LogDebug("clients notified");
        return Result.Ok(game.Code);
    }

    public async Task<Result> FindMatch()
    {
        var result = await CreateGame();
        return result.Success ? Result.Ok() : Result.Err(result.UnwrapErr());
    }

    public async Task<Result<GameCode>> JoinByInvitationCode(string invitationCode)
    {
        var game = gameService.JoinByInvitation(invitationCode, Context.ConnectionId);
        // var code = gameService.GameCodeByInvitation(invitationCode);
        // if (code is null) {
        //     return Result.Err<GameCode>(new ErrorMessage(""));
        // }
        // var game = gameService.JoinGame(code.GameId, Context.ConnectionId);
        return await StartGame(game);
    }

    public Task<Result> LeaveGame(GameCode code)
    {
        gameService.Leave(Context.ConnectionId, code);
        return Task.FromResult(Result.Ok());
    }

    public async Task<Result> Move(Move move)
    {
        // TODO: verify that move is valid
        IGame? game = gameService.GetGame(move.Game);
        if (game.Move(move.Symbol, move.Cell, Context.ConnectionId)) {
            await Opponent(game, move.Symbol).OpponentMoved(move);
            return Result.Ok();
        } else {
            logger.LogWarning("Illegal move attempted");
            return Result.Err(new ErrorMessage("You can not perform this move"));
        }
    }

    IGameClient Cross(IGame game) => Clients.Client(game.CrossesConnection);
    IGameClient Nought(IGame game) => Clients.Client(game.NoughtsConnection);
    IGameClient Opponent(IGame game, Symbol s)
    => s switch {
        Symbol.CROSS => Nought(game),
        Symbol.NOUGHT => Cross(game),
        _ => throw new ArgumentException()
    };
}