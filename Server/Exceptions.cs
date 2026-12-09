using Contracts;

namespace Server.Exceptions;

public abstract record AppError
{
    public sealed record GameLogicViolation(GameLogicViolation.Kind Violation, string? MessageOverride = null) : AppError
    {
        public enum Kind
        {
            Unknown = 0,
            CellIsOccupied,
            OpponentsTurnCross,
            OpponentsTurnNought,
            DuplicateJoinAttempt,
            NoOpponent,
            MidgameJoin,
            GameOver
        }
        protected override ErrorMessage GetErrorMessage()
            => new(MessageOverride ?? Violation switch {
                Kind.Unknown => "Unknown game logic violation",
                Kind.CellIsOccupied => "The cell is already occupied",
                Kind.OpponentsTurnCross => "It is Crosses' turn now",
                Kind.OpponentsTurnNought => "It is Nought's turn now",
                Kind.DuplicateJoinAttempt => "Can't join twice",
                Kind.NoOpponent => "No opponent",
                Kind.MidgameJoin => "Can't join to game which is in progress",
                Kind.GameOver => "The game is over",
                _ => "Unknown game logic violation"
            });
    }
    
    public sealed record AccessViolation(AccessViolation.Kind Violation): AppError
    {
        public enum Kind
        {
            Unknown = 0,
            MoveImpersonation,
            InvalidInvitationCode,
            DoubleSession
        }
        protected override ErrorMessage GetErrorMessage()
            => new(Violation switch {
                Kind.MoveImpersonation => "Attempt to perform opponent's turn",
                Kind.InvalidInvitationCode => "Invalid invitation code",
                Kind.DoubleSession => "Only one game session is allowed per connection",
                _ => "Access violation"
            });


    }
    protected abstract ErrorMessage GetErrorMessage();
    public Result<TOk> ToResult<TOk>() where TOk : class
        => Result.Err<TOk>(GetErrorMessage());
    public Result ToResult() => Result.Err(GetErrorMessage());

    public static implicit operator Exception(AppError e) => new AppServerException(e);
}

[Serializable]
public class AppServerException : System.Exception
{
    public AppError Error { get; private set; }
    public AppServerException(AppError appError, Exception? inner = null) : base(appError.ToResult().UnwrapErr().Message, inner) { Error = appError; }
}
