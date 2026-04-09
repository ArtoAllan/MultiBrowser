using Microsoft.Data.Sqlite;
using MultiBrowser.Models;
using System.Text.Json;
using System.IO;

namespace MultiBrowser.Services;

public class DatabaseService
{
    private static readonly string DbPath;
    private static readonly JsonSerializerOptions JsonOptions = new() 
    { 
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
    };

    static DatabaseService()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dataDir = Path.Combine(appData, "MultiBrowser", "Data");
        Directory.CreateDirectory(dataDir);
        DbPath = Path.Combine(dataDir, "profiles.db");
    }

    public static string GetBrowserDataPath(string profileId)
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var path = Path.Combine(appData, "MultiBrowser", "BrowserData", profileId);
        Directory.CreateDirectory(path);
        return path;
    }

    public void Initialize()
    {
        using var connection = new SqliteConnection($"Data Source={DbPath}");
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS profiles (
                id TEXT PRIMARY KEY,
                name TEXT NOT NULL,
                fingerprint TEXT NOT NULL,
                proxy TEXT,
                tag TEXT,
                notes TEXT,
                group_name TEXT DEFAULT 'Default',
                status TEXT DEFAULT 'stopped',
                created_at TEXT,
                updated_at TEXT
            );
            
            CREATE TABLE IF NOT EXISTS proxies (
                id TEXT PRIMARY KEY,
                name TEXT NOT NULL,
                host TEXT NOT NULL,
                port INTEGER NOT NULL,
                username TEXT,
                password TEXT,
                created_at TEXT
            );
        """;
        command.ExecuteNonQuery();

        // Migration: Add tag column if it doesn't exist
        try
        {
            var checkColumn = connection.CreateCommand();
            checkColumn.CommandText = "PRAGMA table_info(profiles)";
            var hasTag = false;
            using (var reader = checkColumn.ExecuteReader())
            {
                while (reader.Read())
                {
                    if (reader.GetString(1).Equals("tag", StringComparison.OrdinalIgnoreCase))
                    {
                        hasTag = true;
                        break;
                    }
                }
            }

            if (!hasTag)
            {
                var addTag = connection.CreateCommand();
                addTag.CommandText = "ALTER TABLE profiles ADD COLUMN tag TEXT";
                addTag.ExecuteNonQuery();
            }
        }
        catch { /* Column might already exist or other issue */ }
    }

    // ==================== PROFILES ====================

    public List<Profile> GetAllProfiles()
    {
        var profiles = new List<Profile>();
        using var connection = new SqliteConnection($"Data Source={DbPath}");
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, name, fingerprint, proxy, tag, notes, group_name, status, created_at, updated_at 
            FROM profiles 
            ORDER BY created_at DESC
        """;

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            profiles.Add(ReadProfile(reader));
        }

        return profiles;
    }

    public Profile? GetProfile(string id)
    {
        using var connection = new SqliteConnection($"Data Source={DbPath}");
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, name, fingerprint, proxy, tag, notes, group_name, status, created_at, updated_at 
            FROM profiles 
            WHERE id = @id
        """;
        command.Parameters.AddWithValue("@id", id);

        using var reader = command.ExecuteReader();
        if (reader.Read())
        {
            return ReadProfile(reader);
        }
        return null;
    }

    public void SaveProfile(Profile profile)
    {
        profile.UpdatedAt = DateTime.Now;

        using var connection = new SqliteConnection($"Data Source={DbPath}");
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR REPLACE INTO profiles 
            (id, name, fingerprint, proxy, tag, notes, group_name, status, created_at, updated_at)
            VALUES (@id, @name, @fingerprint, @proxy, @tag, @notes, @group, @status, @created, @updated)
        """;
        
        command.Parameters.AddWithValue("@id", profile.Id);
        command.Parameters.AddWithValue("@name", profile.Name);
        command.Parameters.AddWithValue("@fingerprint", JsonSerializer.Serialize(profile.Fingerprint, JsonOptions));
        command.Parameters.AddWithValue("@proxy", profile.Proxy != null ? JsonSerializer.Serialize(profile.Proxy, JsonOptions) : DBNull.Value);
        command.Parameters.AddWithValue("@tag", (object?)profile.Tag ?? DBNull.Value);
        command.Parameters.AddWithValue("@notes", (object?)profile.Notes ?? DBNull.Value);
        command.Parameters.AddWithValue("@group", profile.GroupName);
        command.Parameters.AddWithValue("@status", profile.Status);
        command.Parameters.AddWithValue("@created", profile.CreatedAt.ToString("o"));
        command.Parameters.AddWithValue("@updated", profile.UpdatedAt.ToString("o"));

        command.ExecuteNonQuery();
    }

    public void DeleteProfile(string id)
    {
        using var connection = new SqliteConnection($"Data Source={DbPath}");
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM profiles WHERE id = @id";
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();

        // Also delete browser data
        var browserDataPath = GetBrowserDataPath(id);
        if (Directory.Exists(browserDataPath))
        {
            try { Directory.Delete(browserDataPath, true); } catch { }
        }
    }

    public void UpdateProfileStatus(string id, string status)
    {
        for (int i = 0; i < 3; i++)
        {
            try
            {
                using var connection = new SqliteConnection($"Data Source={DbPath}");
                connection.Open();

                var command = connection.CreateCommand();
                command.CommandText = "UPDATE profiles SET status = @status, updated_at = @updated WHERE id = @id";
                command.Parameters.AddWithValue("@id", id);
                command.Parameters.AddWithValue("@status", status);
                command.Parameters.AddWithValue("@updated", DateTime.Now.ToString("o"));
                command.ExecuteNonQuery();
                break; // success
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 5 && i < 2) // SQLITE_BUSY
            {
                System.Threading.Thread.Sleep(100);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to update profile status: {ex.Message}");
                break;
            }
        }
    }

    public void ResetAllStatuses()
    {
        using var connection = new SqliteConnection($"Data Source={DbPath}");
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "UPDATE profiles SET status = 'stopped' WHERE status != 'stopped'";
        command.ExecuteNonQuery();
    }

    private static Profile ReadProfile(SqliteDataReader reader)
    {
        try
        {
            var profile = new Profile
            {
                Id = reader.GetString(0),
                Name = reader.GetString(1),
                Fingerprint = JsonSerializer.Deserialize<Fingerprint>(reader.GetString(2), JsonOptions) ?? new(),
                Proxy = reader.IsDBNull(3) ? null : JsonSerializer.Deserialize<ProxySettings>(reader.GetString(3), JsonOptions),
                Tag = reader.IsDBNull(4) ? null : reader.GetString(4),
                Notes = reader.IsDBNull(5) ? null : reader.GetString(5),
                GroupName = reader.IsDBNull(6) ? "Default" : reader.GetString(6),
                Status = reader.IsDBNull(7) ? "stopped" : reader.GetString(7),
                CreatedAt = reader.IsDBNull(8) ? DateTime.Now : DateTime.Parse(reader.GetString(8)),
                UpdatedAt = reader.IsDBNull(9) ? DateTime.Now : DateTime.Parse(reader.GetString(9))
            };

            return profile;
        }
        catch (Exception ex)
        {
            // Log error and return a minimal valid profile to prevent crash
            System.Diagnostics.Debug.WriteLine($"ERROR reading profile from database: {ex.Message}");
            return new Profile
            {
                Id = Guid.NewGuid().ToString(),
                Name = "ERROR_PROFILE",
                Fingerprint = new Fingerprint(),
                Status = "error"
            };
        }
    }

    // ==================== PROXIES ====================

    public List<SavedProxy> GetAllProxies()
    {
        var proxies = new List<SavedProxy>();
        using var connection = new SqliteConnection($"Data Source={DbPath}");
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM proxies ORDER BY created_at DESC";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            proxies.Add(new SavedProxy
            {
                Id = reader.GetString(0),
                Name = reader.GetString(1),
                Host = reader.GetString(2),
                Port = reader.GetInt32(3),
                Username = reader.IsDBNull(4) ? null : reader.GetString(4),
                Password = reader.IsDBNull(5) ? null : reader.GetString(5),
                CreatedAt = DateTime.Parse(reader.GetString(6))
            });
        }

        return proxies;
    }

    public void SaveProxy(SavedProxy proxy)
    {
        using var connection = new SqliteConnection($"Data Source={DbPath}");
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR REPLACE INTO proxies 
            (id, name, host, port, username, password, created_at)
            VALUES (@id, @name, @host, @port, @username, @password, @created)
        """;
        
        command.Parameters.AddWithValue("@id", proxy.Id);
        command.Parameters.AddWithValue("@name", proxy.Name);
        command.Parameters.AddWithValue("@host", proxy.Host);
        command.Parameters.AddWithValue("@port", proxy.Port);
        command.Parameters.AddWithValue("@username", (object?)proxy.Username ?? DBNull.Value);
        command.Parameters.AddWithValue("@password", (object?)proxy.Password ?? DBNull.Value);
        command.Parameters.AddWithValue("@created", proxy.CreatedAt.ToString("o"));

        command.ExecuteNonQuery();
    }

    public void DeleteProxy(string id)
    {
        using var connection = new SqliteConnection($"Data Source={DbPath}");
        connection.Open();

        var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM proxies WHERE id = @id";
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }
}
