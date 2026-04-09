using System.Text.Json;

namespace MultiBrowser.Models;

public class SavedProxy
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "";
    public string Host { get; set; } = "";
    public int Port { get; set; } = 8080;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ProxySettings ToProxySettings() => new()
    {
        Host = Host,
        Port = Port,
        Username = Username,
        Password = Password,
        ProxyName = Name
    };

    public override string ToString() => $"{Name} ({Host}:{Port})";
}
