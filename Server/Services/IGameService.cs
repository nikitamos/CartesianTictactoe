using Contracts;

namespace Server.Services;

public interface IGameService
{
    public GameCode CreateGame(string? withJoinedUser);
    public GameCode? GameCodeByInvitation(string invitationCode);
    public IGame GetGame(Guid game);
    public IGame JoinGame(Guid game, string userId);
}