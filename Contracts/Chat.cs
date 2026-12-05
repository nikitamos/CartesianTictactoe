namespace Contracts;

public interface IChatClient
{
    Task ReceiveMessage(string user, string message);
}

[Hub("/chat")]
public interface IChatHub
{
    Task SendMessage(string user, string message);
}
