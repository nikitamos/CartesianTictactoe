using Contracts;
using Microsoft.AspNetCore.SignalR;
using Server.Services;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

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
        var result = await CreateAnyGame();
        return result.Success ? Result.Ok() : Result.Err(result.UnwrapErr());
    }

    public async Task<Result<GameCode>> JoinByInvitationCode(string invitationCode)
    {
        var game = gameService.JoinByInvitation(invitationCode, Context.ConnectionId);
        return await StartGame(game);
    }

    public async Task<Result> LeaveGame(GameCode code)
    {
        gameService.Leave(Context.ConnectionId, code);
        await NotifyGameLeft(code, Context.ConnectionId);
        return Result.Ok();
    }

    public async Task<Result> Move(Move move)
    {
        if (int.Min(move.Cell.Y, move.Cell.X) < 0 || int.Max(move.Cell.X, move.Cell.Y) > 8) {
            return Result.Err(new ErrorMessage("Invalid move"));
        }
        IGame? game = gameService.GetGame(move.Game);
        if (game.Move(move.Symbol, move.Cell, Context.ConnectionId)) {
            await Opponent(game, move.Symbol).OpponentMoved(move);
            return Result.Ok();
        } else {
            logger.LogWarning("Illegal move attempted");
            return Result.Err(new ErrorMessage("You can not perform this move"));
        }
    }

    /// <summary>
    /// Removes the player <paramref name="connectionId"/> from the group
    /// and notifies the opponent that they have left.
    /// </summary>
    public async Task NotifyGameLeft(GameCode code, string connectionId)
    {
        var group = code.GameId.ToString();
        await Groups.RemoveFromGroupAsync(connectionId, group);
        await Clients.Group(group).OpponentLeft(code);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        logger.LogDebug("disconnected");
        if (gameService.Leave(Context.ConnectionId) is { } code) {
            await NotifyGameLeft(code, Context.ConnectionId);
        }
        await base.OnDisconnectedAsync(exception);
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