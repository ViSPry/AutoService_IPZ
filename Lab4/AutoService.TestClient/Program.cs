using System.Net.Sockets;
using System.Text;
using System.Text.Json;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine("AutoService — тестовий TCP-клієнт");
Console.WriteLine("Запустіть сервер, тоді вводьте команду і JSON даних.");
Console.WriteLine("Приклади: PING, REGISTER, LOGIN, ADD_CAR, GET_CARS, CREATE_ORDER, GET_ORDERS");
Console.WriteLine("Для виходу введіть exit. Після LOGIN токен запам'ятовується автоматично.");
string? token = null;
try
{
    using var client = new TcpClient();
    await client.ConnectAsync("127.0.0.1", 5050);
    using var stream = client.GetStream();
    using var reader = new StreamReader(stream, new UTF8Encoding(false), leaveOpen: true);
    using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
    // Кожен запущений EXE створює окреме TCP-з'єднання та сесію у SQLite.
    await writer.WriteLineAsync(JsonSerializer.Serialize(new { Command = "CONNECTION_INFO" }));
    string? infoLine = await reader.ReadLineAsync();
    if (infoLine == null) { Console.WriteLine("Сервер закрив з'єднання."); return; }
    using (var info = JsonDocument.Parse(infoLine))
    {
        var data = info.RootElement.GetProperty("Data");
        Console.WriteLine($"Підключено як клієнт #{data.GetProperty("ClientNumber").GetInt32()}");
        Console.WriteLine($"Активних TCP-клієнтів: {data.GetProperty("ActiveClients").GetInt32()}");
        Console.WriteLine("Вікно потрібно залишати відкритим, щоб клієнт залишався онлайн.");
    }
    while (true)
    {
        Console.Write("\nКоманда: ");
        string? command = Console.ReadLine()?.Trim().ToUpperInvariant();
        if (command == null || command == "EXIT") break;
        if (command.Length == 0) continue;
        Console.Write("Дані JSON (або Enter): ");
        string raw = Console.ReadLine() ?? "";
        try
        {
            object? data = string.IsNullOrWhiteSpace(raw) ? null : JsonSerializer.Deserialize<JsonElement>(raw);
            await writer.WriteLineAsync(JsonSerializer.Serialize(new { Command = command, Token = token, Data = data }));
            string? line = await reader.ReadLineAsync();
            if (line == null) { Console.WriteLine("Сервер від'єднався."); break; }
            using var document = JsonDocument.Parse(line);
            Console.WriteLine(JsonSerializer.Serialize(document.RootElement, new JsonSerializerOptions { WriteIndented = true }));
            if (command == "LOGIN" && document.RootElement.GetProperty("Ok").GetBoolean())
                token = document.RootElement.GetProperty("Data").GetProperty("Token").GetString();
            if (command == "LOGOUT") token = null;
        }
        catch (JsonException) { Console.WriteLine("Неправильний JSON даних."); }
    }
}
catch (SocketException) { Console.WriteLine("Немає з'єднання. Спочатку запустіть AutoService.Server."); }
