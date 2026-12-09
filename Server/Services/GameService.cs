using Contracts;
using Server.Exceptions;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using static Server.Exceptions.AppError;

// using GameImpl = GameLogic.Game;

namespace Server.Services;

public class GameService(ILogger<GameService> logger) : IGameService
{
    ConcurrentDictionary<string, GameCode> _userGames = [];
    ConcurrentDictionary<GameCode, Game> _games = [];
    ConcurrentDictionary<string, GameCode> _invitations = [];
    ConcurrentQueue<Game> _pendingMatches = [];
    public Game CreateGame(string withJoinedUser)
    {

        var code = new GameCode(null, Guid.NewGuid());
        var res = Game.CreateRandom(withJoinedUser, code).Item1;
        while (_games.TryAdd(code, res)) { }
        return res;
    }

    public bool CreateOrJoinGame(string user, [NotNullWhen(false)] out IGame? outGame)
    {
        if (_userGames.ContainsKey(user)) {
            throw new AccessViolation(AccessViolation.Kind.DoubleSession);
        }
        if (_pendingMatches.TryDequeue(out var game)) {
            try {
                game.JoinConnection(user);
                _userGames.TryAdd(user, game.Code);
                outGame = game;
            } catch (Exception) {
                _pendingMatches.Enqueue(game);
                outGame = null;
            }
            return true;
        }
        var res = CreateGame(user);
        _userGames.TryAdd(user, res.Code);
        _pendingMatches.Enqueue(res);
        outGame = res;
        return false;
    }

    GameCode CreateInvitationCode()
    {
        logger.LogDebug("creating invitation code");
        const string CODE_SYMBOLS = "0987654321ABCDEF";
        var guid = Guid.NewGuid();

        while (true) {
            var code = RandomNumberGenerator.GetString(CODE_SYMBOLS, 4);
            var gameCode = new GameCode(code, guid);
            if (_invitations.TryAdd(code, gameCode)) {
                logger.LogDebug("invitation code created: {code}", gameCode);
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
        var code = GameCodeByInvitation(invitationCode) ?? throw new AccessViolation(AccessViolation.Kind.InvalidInvitationCode);
        return JoinGame(code, connection);
    }

    public IGame GetGame(GameCode code)
        => _games[code];


    public IGame JoinGame(GameCode code, string connection)
    {
        if (_userGames.ContainsKey(connection))
            throw new AppError.AccessViolation(AccessViolation.Kind.DoubleSession);
        var game = _games[code];
        game.JoinConnection(connection);
        return game;
    }

    public GameCode CreateGameWithInvitation(string userId)
    {

        var code = CreateInvitationCode();
        while (!_games.TryAdd(code, Game.CreateRandom(userId, code).Item1)) { }
        logger.LogDebug("Game with invitation code `{code}` added to the pool", code.InviteCode);
        return code;
    }

    public void Leave(string userId, GameCode code)
    {
        var game = _games[code];
        game.Leave(userId);

        if (_userGames.Remove(userId, out var code2)) {
            if (code != code2) {
                logger.LogError("User requested to leave the game {gameCode}, but its code {userCode} does not correspond to the code of actual game played by the user.", code.GameId, code2.GameId);
            }
        }

        if (game.CanRemove()) {
            _games.Remove(code, out var _);
        }
    }
    public GameCode? Leave(string userId)
    {
        if (_userGames.TryGetValue(userId, out var code)) {
            Leave(userId, code);
            return code;
        }
        return null;
    }

    private abstract record GameChange
    {
        public sealed record PlayerJoined(string Id) : GameChange;
        public sealed record PlayerMove(Symbol PlayerSymbol, FieldCell Cell) : GameChange;
        public sealed record PlayerLeft(Symbol PlayerSymbol) : GameChange { }
    }

    public class Game : IGame
    {
        // TODO: get rid of data duplication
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
                throw new AccessViolation(AccessViolation.Kind.MoveImpersonation);
            }
        }

    }

    private abstract record GameState()
    {
        [DoesNotReturn]
        protected void Forbidden(string reason = "")
        {
            throw new GameLogicViolation(GameLogicViolation.Kind.Unknown, reason != "" ? reason : "forbidden state change");
        }

        [DoesNotReturn]
        protected void Forbidden(GameLogicViolation.Kind kind)
        {
            throw new GameLogicViolation(kind);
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
                        Forbidden(GameLogicViolation.Kind.DuplicateJoinAttempt);
                        break;
                    case GameChange.PlayerMove pm:
                        Forbidden(GameLogicViolation.Kind.NoOpponent);
                        break;
                    case GameChange.PlayerLeft pl:
                        Forbidden("can't leave");
                        break;
                }
                Forbidden(GameLogicViolation.Kind.Unknown);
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
                        Forbidden(GameLogicViolation.Kind.DuplicateJoinAttempt);
                        break;
                    case GameChange.PlayerMove pm:
                        Forbidden(GameLogicViolation.Kind.NoOpponent);
                        break;
                    case GameChange.PlayerLeft pl:
                        Forbidden("can't leave");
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
                            Forbidden(GameLogicViolation.Kind.MidgameJoin);
                            break;
                        case GameChange.PlayerMove(var symbol, (var x, var y)):
                            if (symbol != Symbol.NOUGHT) {
                                Forbidden(GameLogicViolation.Kind.OpponentsTurnNought);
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
                            Forbidden(GameLogicViolation.Kind.MidgameJoin);
                            break;
                        case GameChange.PlayerMove(var symbol, (var x, var y)):
                            if (symbol != Symbol.CROSS) {
                                Forbidden(GameLogicViolation.Kind.OpponentsTurnNought);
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
                    Forbidden(GameLogicViolation.Kind.GameOver);
                }
                return this;
            }

        }
    }
}

