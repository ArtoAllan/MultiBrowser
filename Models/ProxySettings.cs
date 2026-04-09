namespace MultiBrowser.Models;

public class ProxySettings
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 8080;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string? ProxyName { get; set; }
    
    public bool IsConfigured => !string.IsNullOrEmpty(Host);
    
    public override string ToString()
    {
        if (!IsConfigured) return "";
        if (!string.IsNullOrEmpty(ProxyName)) return ProxyName;
        return $"{Host}:{Port}";
    }
}
