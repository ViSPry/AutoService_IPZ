using Microsoft.Data.Sqlite;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;

namespace AutoService.Server;

public sealed class ServerApi
{
    private readonly Database database;
    private readonly ConcurrentDictionary<string, (string Login, string Role)> sessions = new();
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public ServerApi(Database database) => this.database = database;

    private static T Read<T>(JsonElement data) where T : new()
    {
        if (data.ValueKind != JsonValueKind.Object) throw new ArgumentException("Відсутні дані запиту.");
        return data.Deserialize<T>(JsonOptions) ?? throw new ArgumentException("Некоректні дані.");
    }

    private (string Login, string Role) Require(Request request, bool admin = false)
    {
        if (request.Token == null || !sessions.TryGetValue(request.Token, out var user))
            throw new UnauthorizedAccessException("Спочатку виконайте LOGIN.");
        if (admin && user.Role != "Admin")
            throw new UnauthorizedAccessException("Доступ дозволено лише адміністратору.");
        return user;
    }

    public Response Execute(Request request)
    {
        try
        {
            return request.Command.Trim().ToUpperInvariant() switch
            {
                "PING" => Response.Success(new { Server = "AutoService", Version = 3 }),
                "REGISTER" => Register(Read<RegisterData>(request.Data)),
                "LOGIN" => Login(Read<LoginData>(request.Data)),
                "LOGOUT" => Logout(request),
                "ADD_CAR" => AddCar(request, Read<CarData>(request.Data)),
                "GET_CARS" => GetCars(request),
                "CREATE_ORDER" => CreateOrder(request, Read<OrderData>(request.Data)),
                "GET_ORDERS" => GetOrders(request),
                "GET_CLIENTS" => GetClients(request),
                "GET_ALL_CARS" => GetAllCars(request),
                "GET_ALL_ORDERS" => GetAllOrders(request),
                "UPDATE_STATUS" => UpdateStatus(request, Read<StatusData>(request.Data)),
                _ => Response.Fail("Невідома команда: " + request.Command)
            };
        }
        catch (Exception ex) when (ex is ArgumentException or UnauthorizedAccessException or FormatException or SqliteException)
        {
            return Response.Fail(ex is SqliteException ? "Помилка бази даних або дубльований запис." : ex.Message);
        }
    }

    private Response Register(RegisterData d)
    {
        d.Login = d.Login.Trim(); d.Name = d.Name.Trim();
        if (d.Login.Length < 3 || d.Name.Length == 0 || d.Password.Length < 6)
            return Response.Fail("Потрібні ім'я, логін від 3 символів і пароль від 6 символів.");
        using var db = database.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "INSERT INTO Clients (Login, Name, PasswordHash, Role) VALUES ($login, $name, $hash, 'Client')";
        cmd.Parameters.AddWithValue("$login", d.Login);
        cmd.Parameters.AddWithValue("$name", d.Name);
        cmd.Parameters.AddWithValue("$hash", PasswordService.Hash(d.Password));
        cmd.ExecuteNonQuery();
        return Response.Success(new { d.Login }, "Користувача зареєстровано.");
    }

    private Response Login(LoginData d)
    {
        using var db = database.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT PasswordHash, Role, Name FROM Clients WHERE Login = $login";
        cmd.Parameters.AddWithValue("$login", d.Login.Trim());
        using var reader = cmd.ExecuteReader();
        if (!reader.Read() || !PasswordService.Verify(d.Password, reader.GetString(0)))
            return Response.Fail("Неправильний логін або пароль.");
        string role = reader.GetString(1);
        string name = reader.GetString(2);
        string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        sessions[token] = (d.Login.Trim(), role);
        return Response.Success(new { Token = token, Name = name, Role = role }, "Вхід успішний.");
    }

    private Response Logout(Request r)
    {
        if (r.Token != null) sessions.TryRemove(r.Token, out _);
        return Response.Success(message: "Вихід виконано.");
    }

    private Response AddCar(Request r, CarData d)
    {
        var user = Require(r);
        d.Vin = d.Vin.Trim().ToUpperInvariant();
        if (d.Vin.Length != 17 || !d.Vin.All(char.IsLetterOrDigit) || d.Brand.Trim().Length == 0 || d.Model.Trim().Length == 0 || d.Year < 1900 || d.Year > DateTime.Now.Year + 1)
            return Response.Fail("Перевірте VIN (17 символів), марку, модель і рік.");
        using var db = database.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "INSERT INTO Cars (Vin, OwnerLogin, Brand, Model, Year) VALUES ($vin, $owner, $brand, $model, $year)";
        cmd.Parameters.AddWithValue("$vin", d.Vin);
        cmd.Parameters.AddWithValue("$owner", user.Login);
        cmd.Parameters.AddWithValue("$brand", d.Brand.Trim());
        cmd.Parameters.AddWithValue("$model", d.Model.Trim());
        cmd.Parameters.AddWithValue("$year", d.Year);
        cmd.ExecuteNonQuery();
        return Response.Success(new { d.Vin }, "Автомобіль додано до БД.");
    }

    private Response GetCars(Request r)
    {
        var user = Require(r);
        using var db = database.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT Vin, Brand, Model, Year FROM Cars WHERE OwnerLogin = $login ORDER BY Brand, Model";
        cmd.Parameters.AddWithValue("$login", user.Login);
        using var rd = cmd.ExecuteReader();
        var items = new List<object>();
        while (rd.Read()) items.Add(new { Vin = rd.GetString(0), Brand = rd.GetString(1), Model = rd.GetString(2), Year = rd.GetInt32(3) });
        return Response.Success(items);
    }

    private Response CreateOrder(Request r, OrderData d)
    {
        var user = Require(r);
        if (!DateTime.TryParseExact(d.Date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var date) || date.Date < DateTime.Today || d.Service.Trim().Length == 0)
            return Response.Fail("Вкажіть послугу та дату yyyy-MM-dd (не в минулому).");
        using var db = database.Open();
        using var transaction = db.BeginTransaction();
        using var cmd = db.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = "SELECT Brand || ' ' || Model || ' (' || Year || ')' FROM Cars WHERE Vin = $vin AND OwnerLogin = $login";
        cmd.Parameters.AddWithValue("$vin", d.Vin.Trim());
        cmd.Parameters.AddWithValue("$login", user.Login);
        var car = cmd.ExecuteScalar() as string;
        if (car == null) return Response.Fail("Автомобіль не належить користувачу або відсутній.");
        cmd.CommandText = "SELECT COUNT(*) FROM RepairOrders WHERE Date = $date AND Status != 'Скасовано'";
        cmd.Parameters.AddWithValue("$date", date.ToString("yyyy-MM-dd"));
        if (Convert.ToInt64(cmd.ExecuteScalar()) > 0) return Response.Fail("Дата вже зайнята.");
        cmd.CommandText = "INSERT INTO RepairOrders (OwnerLogin, Car, Service, Date, Status) VALUES ($login, $car, $service, $date, 'Очікує'); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$car", car);
        cmd.Parameters.AddWithValue("$service", d.Service.Trim());
        long id = Convert.ToInt64(cmd.ExecuteScalar());
        transaction.Commit();
        return Response.Success(new { Id = id }, "Запис створено в БД.");
    }

    private Response GetOrders(Request r)
    {
        var user = Require(r);
        return ReadOrders("SELECT Id, OwnerLogin, Car, Service, Date, Status FROM RepairOrders WHERE OwnerLogin = $login ORDER BY Date DESC", user.Login);
    }

    private Response GetAllOrders(Request r)
    {
        Require(r, admin: true);
        return ReadOrders("SELECT Id, OwnerLogin, Car, Service, Date, Status FROM RepairOrders ORDER BY Date DESC");
    }

    private Response ReadOrders(string sql, string? login = null)
    {
        using var db = database.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        if (login != null) cmd.Parameters.AddWithValue("$login", login);
        using var rd = cmd.ExecuteReader();
        var items = new List<object>();
        while (rd.Read()) items.Add(new { Id = rd.GetInt64(0), OwnerLogin = rd.GetString(1), Car = rd.GetString(2), Service = rd.GetString(3), Date = rd.GetString(4), Status = rd.GetString(5) });
        return Response.Success(items);
    }

    private Response GetClients(Request r)
    {
        Require(r, admin: true);
        using var db = database.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT Login, Name, Role FROM Clients ORDER BY Login";
        using var rd = cmd.ExecuteReader();
        var items = new List<object>();
        while (rd.Read()) items.Add(new { Login = rd.GetString(0), Name = rd.GetString(1), Role = rd.GetString(2) });
        return Response.Success(items);
    }

    private Response GetAllCars(Request r)
    {
        Require(r, admin: true);
        using var db = database.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT Vin, OwnerLogin, Brand, Model, Year FROM Cars ORDER BY OwnerLogin, Brand";
        using var rd = cmd.ExecuteReader();
        var items = new List<object>();
        while (rd.Read()) items.Add(new { Vin = rd.GetString(0), OwnerLogin = rd.GetString(1), Brand = rd.GetString(2), Model = rd.GetString(3), Year = rd.GetInt32(4) });
        return Response.Success(items);
    }

    private Response UpdateStatus(Request r, StatusData d)
    {
        Require(r, admin: true);
        if (d.Status is not ("Очікує" or "У роботі" or "Завершено" or "Скасовано")) return Response.Fail("Невідомий статус.");
        using var db = database.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "UPDATE RepairOrders SET Status = $status WHERE Id = $id";
        cmd.Parameters.AddWithValue("$status", d.Status);
        cmd.Parameters.AddWithValue("$id", d.Id);
        int count = cmd.ExecuteNonQuery();
        return count == 0 ? Response.Fail("Замовлення не знайдено.") : Response.Success(message: "Статус змінено.");
    }
}
