namespace AutoService.Networking;

public static class ConnectionState
{
    public static ServerConnection Current { get; } = new();
}
