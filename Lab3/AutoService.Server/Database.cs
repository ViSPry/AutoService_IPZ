using Microsoft.Data.Sqlite;

namespace AutoService.Server;

public sealed class Database
{
    private readonly string connectionString;

    public Database(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        connectionString = new SqliteConnectionStringBuilder { DataSource = path }.ToString();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Clients (
                Login TEXT PRIMARY KEY COLLATE NOCASE,
                Name TEXT NOT NULL,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL DEFAULT 'Client'
            );
            CREATE TABLE IF NOT EXISTS Cars (
                Vin TEXT PRIMARY KEY COLLATE NOCASE,
                OwnerLogin TEXT NOT NULL,
                Brand TEXT NOT NULL,
                Model TEXT NOT NULL,
                Year INTEGER NOT NULL,
                FOREIGN KEY (OwnerLogin) REFERENCES Clients(Login)
            );
            CREATE TABLE IF NOT EXISTS ActiveConnections (
                SessionId TEXT PRIMARY KEY,
                ClientNumber INTEGER NOT NULL,
                Login TEXT,
                ConnectedAt TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS ActivityLog (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SessionId TEXT NOT NULL,
                Login TEXT NOT NULL,
                Action TEXT NOT NULL,
                Details TEXT NOT NULL,
                CreatedAt TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS RepairOrders (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                OwnerLogin TEXT NOT NULL,
                Car TEXT NOT NULL,
                Service TEXT NOT NULL,
                Date TEXT NOT NULL,
                Status TEXT NOT NULL DEFAULT 'Очікує',
                FOREIGN KEY (OwnerLogin) REFERENCES Clients(Login)
            );
            """;
        command.ExecuteNonQuery();
        // Після перезапуску сервера старі TCP-з'єднання вже не активні.
        using (var cleanup = connection.CreateCommand())
        {
            cleanup.CommandText = "DELETE FROM ActiveConnections";
            cleanup.ExecuteNonQuery();
        }
        // Демонстраційний адміністратор лише для локального навчального проєкту.
        using var seed = connection.CreateCommand();
        seed.CommandText = "INSERT OR IGNORE INTO Clients (Login, Name, PasswordHash, Role) VALUES ('admin', 'Адміністратор', $hash, 'Admin')";
        seed.Parameters.AddWithValue("$hash", PasswordService.Hash("admin123"));
        seed.ExecuteNonQuery();
    }

    public int AddConnection(string sessionId, int clientNumber)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO ActiveConnections (SessionId, ClientNumber, ConnectedAt) VALUES ($id, $number, $time)";
        command.Parameters.AddWithValue("$id", sessionId);
        command.Parameters.AddWithValue("$number", clientNumber);
        command.Parameters.AddWithValue("$time", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        command.ExecuteNonQuery();
        return CountConnections(connection);
    }

    public int SetConnectionLogin(string sessionId, string login)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE ActiveConnections SET Login = $login WHERE SessionId = $id";
        command.Parameters.AddWithValue("$login", login);
        command.Parameters.AddWithValue("$id", sessionId);
        command.ExecuteNonQuery();
        return CountConnections(connection);
    }

    public int RemoveConnection(string sessionId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM ActiveConnections WHERE SessionId = $id";
        command.Parameters.AddWithValue("$id", sessionId);
        command.ExecuteNonQuery();
        return CountConnections(connection);
    }

    public string? GetConnectionLogin(string sessionId)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT Login FROM ActiveConnections WHERE SessionId = $id";
        cmd.Parameters.AddWithValue("$id", sessionId);
        return cmd.ExecuteScalar() as string;
    }

    public void LogEvent(string sessionId, string login, string action, string details)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "INSERT INTO ActivityLog(SessionId, Login, Action, Details, CreatedAt) VALUES ($id,$login,$action,$details,$time)";
        cmd.Parameters.AddWithValue("$id", sessionId);
        cmd.Parameters.AddWithValue("$login", login);
        cmd.Parameters.AddWithValue("$action", action);
        cmd.Parameters.AddWithValue("$details", details);
        cmd.Parameters.AddWithValue("$time", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        cmd.ExecuteNonQuery();
    }

    public int GetConnectionCount()
    {
        using var connection = Open();
        return CountConnections(connection);
    }

    private static int CountConnections(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM ActiveConnections";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000;";
        cmd.ExecuteNonQuery();
        return connection;
    }
}
