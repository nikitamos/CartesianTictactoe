using Contracts;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

namespace Server.Services;

public class GameService : IGameService
{
    public GameService()
    {
        Console.WriteLine("GameService created");
    }
    ConcurrentDictionary<GameCode, Game> _games = [];
    ConcurrentDictionary<string, GameCode> _invitations = [];
    ConcurrentQueue<Game> _pendingMatches = [];
    public Game CreateGame(string withJoinedUser)
    {
        var code = CreateInvitationCode();
        var res = Game.CreateRandom(withJoinedUser, code).Item1;
            
        while (_games.TryAdd(code, res)) { }
        return res;
    }

    public bool CreateOrJoinGame(string user, [NotNullWhen(false)] out IGame? outGame)
    {
        if (_pendingMatches.TryDequeue(out var game)) {
            try {
                game.JoinConnection(user);
                outGame = game;
            } catch (Exception) {
                _pendingMatches.Enqueue(game);
                outGame = null;
            }
            return true;
        }
        var res = CreateGame(user);
        _pendingMatches.Enqueue(res);
        outGame = res;
        return false;
    }

    GameCode CreateInvitationCode()
    {
        const string CODE_SYMBOLS = "0987654321ABCDEF";
        var guid = Guid.NewGuid();

            Console.WriteLine("created guid: " + guid);

        while (true) {
            var code = RandomNumberGenerator.GetString(CODE_SYMBOLS, 4);
            var gameCode = new GameCode(code, guid);
        
            if (_invitations.TryAdd(code, gameCode)) {
                return gameCode;
            }
        }
    }

    public GameCode? GameCodeByInvitation(string invitationCode)
    {
        if (_invitations.Remove(invitationCode.ToUpper(), out var code)) {
            return code;
        }
        return null;
    }

    public IGame JoinByInvitation(string invitationCode, string connection)
    {
        var code = GameCodeByInvitation(invitationCode) ?? throw new ArgumentException();
        var game = _games[code];
        game.JoinConnection(connection);
        return game;
    }

    public IGame GetGame(GameCode code)
        => _games[code];

    public IGame JoinGame(GameCode code, string connection)
    {
        var game = _games[code];
        game.JoinConnection(connection);
        return game;
    }

    public GameCode CreateGameWithInvitation(string userId)
    {
        var code = CreateInvitationCode();
        while (!_games.TryAdd(code, Game.CreateRandom(userId, code).Item1)) { }
        return code;
    }

    public void Leave(string userId, GameCode code)
    {
        var game = _games[code];
        game.Leave(userId);
        if (game.CanRemove()) {
            _games.Remove(code, out var _);
        }
    }

    private abstract record GameChange
    {
        public sealed record PlayerJoined(string Id) : GameChange;
        public sealed record PlayerMove(Symbol PlayerSymbol, FieldCell Cell) : GameChange;
        public sealed record PlayerLeft(Symbol PlayerSymbol) : GameChange { }
    }

    public class Game : IGame
    {
        private string? _noughts;
        private string? _crosses;
        private Lock _lock = new();
        private GameState _state;
        public GameCode Code { get; }

        public string NoughtsConnection { get => _noughts ?? throw new InvalidOperationException(); private set => _noughts = value; }
        public string CrossesConnection { get => _crosses ?? throw new InvalidOperationException(); private set => _noughts = value; }

        public Game(string connection, bool noughts, GameCode code)
        {
            if (noughts) {
                _state = new GameState.NoughtsJoined(connection);
                NoughtsConnection = connection;
            } else {
                _state = new GameState.CrossesJoined(connection);
                CrossesConnection = connection;
            }
            Code = code;
        }


        public void Leave(string userId)
        {
            lock (_lock) {
                if (userId == _noughts) {
                    _state = _state.Dispatch(new GameChange.PlayerLeft(Symbol.NOUGHT));
                    _noughts = null;
                } else {
                    _state = _state.Dispatch(new GameChange.PlayerLeft(Symbol.CROSS));
                    _crosses = null;
                }
            }
        }

        public bool CanRemove()
        {
            lock (_lock) {
                return _noughts == null && _crosses == null;
            }
        }

        public void JoinConnection(string connection)
        {
            lock (_lock) {
                _noughts ??= connection;
                _crosses ??= connection;
                _state = _state.Dispatch(new GameChange.PlayerJoined(connection));
            }
        }

        public static (Game, Symbol) CreateRandom(string connection, GameCode code)
        {
            bool noughts = Random.Shared.Next(2) == 1;
            return (new Game(connection, noughts, code), noughts ? Symbol.NOUGHT : Symbol.CROSS);
        }

        public bool Move(Symbol symbol, FieldCell cell, string client)
        {
            lock (_lock) {
                if (symbol == Symbol.NOUGHT && client == _noughts || symbol == Symbol.CROSS && client == _crosses) {
                    _state = _state.Dispatch(new GameChange.PlayerMove(symbol, cell));
                    return true;
                }
                return false;
            }
        }

    }

    private abstract record GameState()
    {
        [DoesNotReturn]
        protected void Forbidden(string reason = "")
        {
            throw new ArgumentException(reason != "" ? reason : "forbidden state change");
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

