using Contracts;

namespace Server.Services;

public interface IGame
{
    string NoughtsConnection { get; }
    string CrossesConnection { get; }
    GameCode Code { get; }
    /// <summary>
    /// Returns <see cref="false"/> if client validation fails.
    /// Returns <see cref="true"/> if move is allowed and has been recorder.
    /// Otherwise, throws an exception.
    /// </summary>
    bool Move(Symbol symbol, FieldCell cell, string client);
}