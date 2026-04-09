namespace MultiBrowser.Models;

public class Profile
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "New Profile";
    public Fingerprint Fingerprint { get; set; } = new();
    public ProxySettings? Proxy { get; set; }
    public string? Tag { get; set; }
    public string? Notes { get; set; }
    public string GroupName { get; set; } = "Default";
    public string Status { get; set; } = "stopped"; // stopped, running
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
