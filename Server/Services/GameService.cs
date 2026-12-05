using Contracts;
using System.Diagnostics.CodeAnalysis;

namespace Server.Services;

public class GameService : IGameService
{
    Dictionary<GameCode, GameState> _games = [];
    public GameCode CreateGame(string? withJoinedUser)
    {
        throw new NotImplementedException();
    }

    public GameCode? GameCodeByInvitation(string invitationCode)
    {
        throw new NotImplementedException();
    }

    public IGame GetGame(Guid game)
    {
        throw new NotImplementedException();
    }

    public IGame JoinGame(Guid game, string userId)
    {
        throw new NotImplementedException();
    }

    private abstract record GameChange
    {
        public sealed record PlayerJoined(string Id) : GameChange;
        public sealed record PlayerMove(Symbol PlayerSymbol, FieldCell Cell) : GameChange;
        public sealed record PlayerLeft(Symbol PlayerSymbol) : GameChange { }
    }

    private class Game : IGame
    {
        private string? _noughts;
        private string? _crosses;
        private GameState _state;

        public string NoughtsConnection { get => _noughts ?? throw new InvalidOperationException(); private set => _noughts = value; }
        public string CrossesConnection { get => _crosses ?? throw new InvalidOperationException(); private set => _noughts = value; }
        public Game(string connection)
        {
            if (Random.Shared.Next(2) == 1) {
                _state = new GameState.NoughtsJoined(connection);
                NoughtsConnection = connection;
            } else {
                _state = new GameState.CrossesJoined(connection);
                CrossesConnection = connection;
            }
        }

    }

    private abstract record GameState()
    {
        [DoesNotReturn]
        protected void Forbidden(string reason = "")
        {
            throw new ArgumentException(reason != "" ? reason : "forbidden translation");
        }

        public abstract GameState Dispatch(GameChange change);

        public sealed record NoughtsJoined(string NoughtsConnection) : GameState
        {
            public override GameState Dispatch(GameChange change)
            {
                switch (change) {
                    case GameChange.PlayerJoined(var newConnection):
                        if (newConnection != NoughtsConnection) {
                            return new Playing.CrossesMove(NoughtsConnection, newConnection);
                        }
                        Forbidden("");
                        break;
                    case GameChange.PlayerMove pm:
                        Forbidden();
                        break;
                    case GameChange.PlayerLeft pl:
                        Forbidden();
                        break;
                }
                Forbidden("Invalid state");
                return null!;
            }
        }
        public sealed record CrossesJoined(string CrossesConnection) : GameState
        {
            public override GameState Dispatch(GameChange change)
            {
                switch (change) {
                    case GameChange.PlayerJoined(var newConnection):
                        if (newConnection != CrossesConnection) {
                            return new Playing.CrossesMove(newConnection, CrossesConnection);
                        }
                        Forbidden("Attempt to join twice");
                        break;
                    case GameChange.PlayerMove pm:
                        Forbidden();
                        break;
                    case GameChange.PlayerLeft pl:
                        Forbidden();
                        break;
                }
                Forbidden("Invalid state");
                return null!;
            }

        }
        public abstract record Playing(string NoughtsConnection, string CrossesConnection) : GameState
        {
            public sealed record NoughtsMove(string NoughtsConnection, string CrossesConnection) : Playing(NoughtsConnection, CrossesConnection)
            {
                public override GameState Dispatch(GameChange change)
                {
                    switch (change) {
                        case GameChange.PlayerJoined:
                            Forbidden("Game is already in progress");
                            break;
                        case GameChange.PlayerMove(var symbol, (var x, var y)):
                            if (symbol != Symbol.NOUGHT) {
                                Forbidden("It's noughts' turn");
                            }
                            // TODO perform actual move
                            return new CrossesMove(NoughtsConnection, CrossesConnection);
                        case GameChange.PlayerLeft pl:
                            return new GameFinished();
                    }
                    Forbidden("Invalid state");
                    return null!;
                }
            }
            public sealed record CrossesMove(string NoughtsConnection, string CrossesConnection) : Playing(NoughtsConnection, CrossesConnection)
            {
                public override GameState Dispatch(GameChange change)
                {
                    switch (change) {
                        case GameChange.PlayerJoined:
                            Forbidden("Game is already in progress");
                            break;
                        case GameChange.PlayerMove(var symbol, (var x, var y)):
                            if (symbol != Symbol.CROSS) {
                                Forbidden("It's crosses' turn");
                            }
                            // TODO perform actual move
                            // If game is finished, return finished
                            return new NoughtsMove(NoughtsConnection, CrossesConnection);
                        case GameChange.PlayerLeft:
                            return new GameFinished();
                    }
                    Forbidden("Invalid state");
                    return null!;
                }
            }
        }
        public sealed record GameFinished : GameState
        {
            public override GameState Dispatch(GameChange change)
            {
                if (change is not GameChange.PlayerLeft) {
                    Forbidden("The game is finished.");
                }
                return this;
            }

        }
    }
}

