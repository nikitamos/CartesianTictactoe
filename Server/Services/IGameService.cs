using Contracts;
using System.Diagnostics.CodeAnalysis;

namespace Server.Services;

public interface IGameService
{
    bool CreateOrJoinGame(string userId, [NotNullWhen(false)] out IGame? game);
    GameCode CreateGameWithInvitation(string userId);
    GameCode? GameCodeByInvitation(string invitationCode);
    void Leave(string userId, GameCode game);
    GameCode? Leave(string userId);
    IGame JoinByInvitation(string invitationCode, string userId);
    IGame GetGame(GameCode game);
    IGame JoinGame(GameCode game, string userId);
}