using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using MultiBrowser.Models;
using MultiBrowser.Services;
using MultiBrowser.Models.Campaigns;

namespace MultiBrowser.Services;

[ComVisible(true)]
public class WebBridge
{
    private readonly DatabaseService _database;
    private readonly BrowserService _browser;
    private readonly FingerprintService _fingerprint;
    private readonly CampaignService _campaign;
    private static readonly System.Text.Json.JsonSerializerOptions _jsonOptions = new() 
    { 
        PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase 
    };

    public WebBridge(DatabaseService database, BrowserService browser, FingerprintService fingerprint)
    {
        _database = database;
        _browser = browser;
        _fingerprint = fingerprint;
        _campaign = new CampaignService();
        _campaign.Reload();
    }

    private string ToJson(object obj) => System.Text.Json.JsonSerializer.Serialize(obj, _jsonOptions);

    // === PROFILES ===
    public string GetProfiles() => ToJson(_database.GetAllProfiles());

    public async Task<string> CreateProfile(string jsonData)
    {
        var profile = System.Text.Json.JsonSerializer.Deserialize<Profile>(jsonData, _jsonOptions);
        if (profile == null) return "Invalid profile data";
        
        if (string.IsNullOrEmpty(profile.Id)) profile.Id = Guid.NewGuid().ToString();
        profile.CreatedAt = DateTime.Now;
        profile.UpdatedAt = DateTime.Now;
        profile.Status = "stopped";
        
        _database.SaveProfile(profile);
        return ToJson(profile);
    }

    public async Task<string> LaunchProfile(string id)
    {
        var profile = _database.GetProfile(id);
        if (profile == null) return ToJson(new { message = "Profile not found", status = "error" });

        var (success, msg) = await _browser.LaunchBrowserAsync(profile);
        return ToJson(new { message = msg, status = success ? "running" : "stopped" });
    }

    public async Task StopProfile(string id) => await _browser.CloseBrowserAsync(id);

    public void DeleteProfile(string id) => _database.DeleteProfile(id);

    // === PROXIES ===
    public string GetProxies() => ToJson(_database.GetAllProxies());

    public string CreateProxy(string jsonData)
    {
        var proxy = System.Text.Json.JsonSerializer.Deserialize<SavedProxy>(jsonData, _jsonOptions);
        if (proxy == null) return "Invalid data";
        if (string.IsNullOrEmpty(proxy.Id)) proxy.Id = Guid.NewGuid().ToString();
        proxy.CreatedAt = DateTime.Now;
        _database.SaveProxy(proxy);
        return ToJson(proxy);
    }

    public void DeleteProxy(string id) => _database.DeleteProxy(id);

    // === BRANDS & REVIEWS ===
    public string GetBrands() => ToJson(_campaign.GetAllCampaigns());

    public string CreateBrand(string jsonData)
    {
        var brand = System.Text.Json.JsonSerializer.Deserialize<MultiBrowser.Models.Campaigns.BrandCampaign>(jsonData, _jsonOptions);
        if (brand == null) return "Invalid data";
        var result = _campaign.GetOrCreateBrand(brand.Name, brand.Domain);
        return ToJson(result);
    }

    public string GetReviews(int? brandId)
    {
        var brands = _campaign.GetAllCampaigns();
        if (brandId.HasValue)
        {
            // Note: Our CampaignService brands don't use integer IDs by default, 
            // but the WebModel uses sqlite-style IDs. We'll need to map them or use index.
            var brand = brands.ElementAtOrDefault(brandId.Value);
            return ToJson(brand?.Reviews ?? new List<MultiBrowser.Models.Campaigns.ReviewItem>());
        }
        return ToJson(brands.SelectMany(b => b.Reviews).ToList());
    }

    // === MISC ===
    public string GenerateFingerprint(string os) => ToJson(_fingerprint.Generate(os));
}
