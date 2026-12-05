using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Contracts;

public record ErrorMessage(string Message);
public record struct Result<TOk>(
    TOk? Data, ErrorMessage? ErrorMessage)
    where TOk : class
{
    public bool Success => Data is not null;
    public TOk Unwrap() => Data ?? throw new InvalidOperationException($"Response does not contain valid data: {ErrorMessage?.Message}");
    public ErrorMessage UnwrapErr() => ErrorMessage ?? throw new InvalidOperationException("Response does not contain valid error");
}

public record struct Result(ErrorMessage? ErrorMessage)
{
    public static Result<TOk> Ok<TOk>(TOk value) where TOk : class
    => new Result<TOk>(value, null);
    public static Result Ok() => new Result(null);
    public static Result<TOk> Err<TOk>(ErrorMessage error) where TOk : class
        => new Result<TOk>(null, error);
    public static Result Err(ErrorMessage error)
        => new Result(error);


    public bool Success => ErrorMessage is null;
    public void Unwrap() {
        if (ErrorMessage is not null)
            throw new InvalidOperationException("Response does not contain valid data");
    }
    public ErrorMessage UnwrapErr() => ErrorMessage ?? throw new InvalidOperationException("Response does not contain valid error");
}

public enum Symbol
{
    CROSS,
    NOUGHT
}

public record struct FieldCell(
    [property: Range(0, 8)] int X,
    [property: Range(0, 8)] int Y
);

public record Move(Symbol Symbol, FieldCell Cell, GameCode Game);

public record GameCode(string? InviteCode, Guid GameId);

[Hub("/Game/Lobby")]
public interface IGameHub
{
    /// <summary>
    /// Starts looking for a random game.
    /// </summary>
    Task<Result> FindMatch();
    /// <summary>
    /// Creates a game with an invitation code and joins client to that game.
    /// </summary>
    Task<Result<GameCode>> CreateGame();
    /// <summary>
    /// Leaves current game
    /// </summary>
    /// <param name="code"></param>
    Task<Result> LeaveGame(GameCode code);

    /// <summary>
    /// Joins to the game by invitation code. If returned result is 
    /// </summary>
    /// <param name="invitationCode"></param>
    /// <returns></returns>
    Task<Result<GameCode>> JoinByInvitationCode(string invitationCode);
    /// <summary>
    /// Sends move to the server
    /// </summary>
    /// <returns>Success if the move is accepted, Error if not.</returns>
    Task<Result> Move(Move move);
}

public interface IGameClient
{
    /// <summary>
    /// Notifies the client that the opponent has joined the game
    /// and it has started.
    /// </summary>
    Task GameCreated(GameCode code, Symbol ownSymbol);
    /// <summary>
    /// Notifies the client that the opponent has performed move.
    /// If the game is not finished, then client's turn starts.
    /// </summary>
    Task OpponentMoved(Move move);

    /// <summary>
    /// Notifies the client that the opponent has left the game
    /// </summary>
    Task OpponentLeft(GameCode code);
}
