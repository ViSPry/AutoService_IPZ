using System.Text.Json;
using System.Text.Json.Serialization;

namespace AutoService.Server;

public sealed class Request
{
    public string Command { get; set; } = "";
    public string? Token { get; set; }
    public JsonElement Data { get; set; }
}

public sealed class Response
{
    public bool Ok { get; set; }
    public string Message { get; set; } = "";
    public object? Data { get; set; }
    public static Response Success(object? data = null, string message = "OK") => new() { Ok = true, Data = data, Message = message };
    public static Response Fail(string message) => new() { Ok = false, Message = message };
}

public sealed class RegisterData
{
    public string Name { get; set; } = "";
    public string Login { get; set; } = "";
    public string Password { get; set; } = "";
}
public sealed class LoginData
{
    public string Login { get; set; } = "";
    public string Password { get; set; } = "";
}
public sealed class CarData
{
    public string Brand { get; set; } = "";
    public string Model { get; set; } = "";
    public int Year { get; set; }
    public string Vin { get; set; } = "";
}
public sealed class OrderData
{
    public string Vin { get; set; } = "";
    public string Service { get; set; } = "";
    public string Date { get; set; } = "";
}
public sealed class StatusData
{
    public int Id { get; set; }
    public string Status { get; set; } = "";
}
