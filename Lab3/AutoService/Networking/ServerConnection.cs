using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace AutoService.Networking;

// Одне постійне TCP-з'єднання на один запущений екземпляр графічної програми.
public sealed class ServerConnection : IDisposable
{
    private TcpClient? client;
    private StreamReader? reader;
    private StreamWriter? writer;
    public string? Token { get; private set; }
    public bool IsConnected => client?.Connected == true;

    public async Task ConnectAsync()
    {
        if (client != null) return;
        var tcp = new TcpClient();
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await tcp.ConnectAsync("127.0.0.1", 5050, timeout.Token);
            var stream = tcp.GetStream();
            reader = new StreamReader(stream, new UTF8Encoding(false), leaveOpen: true);
            writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
            client = tcp;
        }
        catch { tcp.Dispose(); throw; }
    }

    public async Task<JsonElement> SendAsync(string command, object? data = null)
    {
        if (writer == null || reader == null) throw new IOException("Немає з'єднання із сервером.");
        string json = JsonSerializer.Serialize(new { Command = command, Token, Data = data });
        await writer.WriteLineAsync(json);
        string line = await reader.ReadLineAsync() ?? throw new IOException("Сервер закрив з'єднання.");
        using var document = JsonDocument.Parse(line);
        JsonElement response = document.RootElement.Clone();
        if (!response.GetProperty("Ok").GetBoolean())
            throw new InvalidOperationException(response.GetProperty("Message").GetString() ?? "Помилка сервера.");
        return response;
    }

    public async Task<JsonElement> LoginAsync(string login, string password)
    {
        await ConnectAsync();
        try
        {
            JsonElement response = await SendAsync("LOGIN", new { Login = login, Password = password });
            Token = response.GetProperty("Data").GetProperty("Token").GetString();
            return response.GetProperty("Data");
        }
        catch { Dispose(); throw; }
    }

    public async Task LogoutAsync()
    {
        try { if (Token != null) await SendAsync("LOGOUT"); }
        finally { Dispose(); }
    }

    public void Dispose()
    {
        Token = null;
        writer?.Dispose(); reader?.Dispose(); client?.Dispose();
        writer = null; reader = null; client = null;
    }
}
