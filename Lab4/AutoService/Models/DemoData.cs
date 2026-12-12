using System.Text.Json;
using System.Security.Cryptography;
using System.Collections.ObjectModel;
namespace AutoService.Models;
public class StorageData
{
    public List<Client> Clients { get; set; } = new();
    public List<Car> Cars { get; set; } = new();
    public List<RepairOrder> Orders { get; set; } = new();
}
public static class DemoData
{
    private static readonly string FilePath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AutoServiceLR2", "data.json");
    public static ObservableCollection<Client> Clients { get; } = new();
    public static ObservableCollection<Car> Cars { get; } = new();
    public static ObservableCollection<RepairOrder> Orders { get; } = new();
    public static Client? CurrentUser { get; set; }
    public static string Hash(string password)
    {
        // Навчальна локальна реалізація: PBKDF2 з випадковою сіллю.
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100000, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
    }
    public static bool Verify(string password, string stored)
    {
        var parts = stored.Split(':');
        if (parts.Length != 2) return false;
        byte[] salt = Convert.FromBase64String(parts[0]);
        byte[] expected = Convert.FromBase64String(parts[1]);
        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100000, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
    public static void Load()
    {
        var data = System.IO.File.Exists(FilePath) ? JsonSerializer.Deserialize<StorageData>(System.IO.File.ReadAllText(FilePath)) ?? new StorageData() : new StorageData();
        Clients.Clear(); Cars.Clear(); Orders.Clear();
        foreach (var item in data.Clients) Clients.Add(item);
        foreach (var item in data.Cars) Cars.Add(item);
        foreach (var item in data.Orders) Orders.Add(item);
        if (!Clients.Any(x => x.Login.Equals("admin", StringComparison.OrdinalIgnoreCase)))
        {
            Clients.Add(new Client { Name = "Демонстраційний адміністратор", Login = "admin", PasswordHash = Hash("admin123"), Role = "Admin" });
            Save();
        }
    }
    public static void Save()
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(FilePath)!);
        var data = new StorageData { Clients = Clients.ToList(), Cars = Cars.ToList(), Orders = Orders.ToList() };
        System.IO.File.WriteAllText(FilePath, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
    }
}
