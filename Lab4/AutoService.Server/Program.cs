using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using AutoService.Server;

Console.OutputEncoding = Encoding.UTF8;
// Окремі параметри для ізольованого запуску інтеграційних тестів.
// Звичайний запуск зберігає попередні налаштування та основну БД.
int port = 5050;
string dbPath = Path.Combine(AppContext.BaseDirectory, "Data", "autoservice.db");
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--port" && i + 1 < args.Length && int.TryParse(args[++i], out int customPort) && customPort is >= 1 and <= 65535)
        port = customPort;
    else if (args[i] == "--db" && i + 1 < args.Length)
        dbPath = Path.GetFullPath(args[++i]);
}
var database = new Database(dbPath);
var api = new ServerApi(database);
var listener = new TcpListener(IPAddress.Loopback, port);
listener.Start();
Console.WriteLine($"AutoService TCP server: 127.0.0.1:{port}");
Console.WriteLine($"SQLite: {dbPath}");
Console.WriteLine("Ctrl+C — зупинити сервер.");
Console.WriteLine("Активні підключення зберігаються у таблиці SQLite: ActiveConnections");
int nextClientNumber = 0;

while (true)
{
    TcpClient client = await listener.AcceptTcpClientAsync();
    int clientNumber = Interlocked.Increment(ref nextClientNumber);
    string sessionId = Guid.NewGuid().ToString("N");
    _ = Task.Run(async () =>
    {
        using (client)
        {
            bool registered = false;
            try
            {
                int count = database.AddConnection(sessionId, clientNumber);
                registered = true;
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Клієнт #{clientNumber} ПІДКЛЮЧИВСЯ. Активних: {count}");
                using var stream = client.GetStream();
                using var reader = new StreamReader(stream, new UTF8Encoding(false), leaveOpen: true);
                using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
                string? line;
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    Response response;
                    try
                    {
                        var request = JsonSerializer.Deserialize<Request>(line, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        if (request?.Command?.Equals("CONNECTION_INFO", StringComparison.OrdinalIgnoreCase) == true)
                        {
                            response = Response.Success(new
                            {
                                ClientNumber = clientNumber,
                                SessionId = sessionId,
                                ActiveClients = database.GetConnectionCount()
                            });
                        }
                        else
                        {
                            response = request == null ? Response.Fail("Порожній запит.") : api.Execute(request);
                        }
                        if (request?.Command?.Equals("LOGIN", StringComparison.OrdinalIgnoreCase) == true
                            && response.Ok && request.Data.ValueKind == JsonValueKind.Object
                            && request.Data.TryGetProperty("Login", out var loginProperty))
                        {
                            string? login = loginProperty.GetString();
                            if (!string.IsNullOrWhiteSpace(login))
                            {
                                database.SetConnectionLogin(sessionId, login);
                                database.LogEvent(sessionId, login, "LOGIN", "Успішний вхід");
                                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Клієнт #{clientNumber} увійшов як {login}. Активних TCP: {database.GetConnectionCount()}");
                            }
                        }
                        if (request?.Command?.Equals("LOGOUT", StringComparison.OrdinalIgnoreCase) == true && response.Ok)
                            database.SetConnectionLogin(sessionId, "");
                        if (request != null && response.Ok && request.Command.Equals("ADD_CAR", StringComparison.OrdinalIgnoreCase))
                        {
                            var d = request.Data;
                            string owner = database.GetConnectionLogin(sessionId) ?? "невідомий";
                            string brand = d.TryGetProperty("Brand", out var b) ? b.GetString() ?? "" : "";
                            string model = d.TryGetProperty("Model", out var m) ? m.GetString() ?? "" : "";
                            string vin = d.TryGetProperty("Vin", out var v) ? v.GetString() ?? "" : "";
                            database.LogEvent(sessionId, owner, "ADD_CAR", $"{brand} {model}; VIN: {vin}");
                            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Клієнт #{clientNumber} ({owner}) додав автомобіль: {brand} {model}, VIN {vin}");
                        }
                        if (request != null && response.Ok && request.Command.Equals("CREATE_ORDER", StringComparison.OrdinalIgnoreCase))
                        {
                            string owner = database.GetConnectionLogin(sessionId) ?? "невідомий";
                            database.LogEvent(sessionId, owner, "CREATE_ORDER", request.Data.GetRawText());
                            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Клієнт #{clientNumber} ({owner}) створив замовлення");
                        }
                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Клієнт #{clientNumber} | {request?.Command ?? "INVALID"}: {response.Message}");
                    }
                    catch (JsonException)
                    {
                        response = Response.Fail("Некоректний JSON.");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Помилка: " + ex.Message);
                        response = Response.Fail("Внутрішня помилка сервера.");
                    }
                    await writer.WriteLineAsync(JsonSerializer.Serialize(response));
                }
            }
            catch (IOException) { /* Клієнт від'єднався. */ }
            catch (SocketException) { /* Клієнт від'єднався. */ }
            catch (Exception ex) { Console.WriteLine($"Помилка клієнта #{clientNumber}: {ex.Message}"); }
            finally
            {
                if (registered)
                {
                    try
                    {
                        int count = database.RemoveConnection(sessionId);
                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Клієнт #{clientNumber} ВІДКЛЮЧИВСЯ. Активних: {count}");
                    }
                    catch (Exception ex) { Console.WriteLine("Помилка оновлення підключень: " + ex.Message); }
                }
            }
        }
    });
}
