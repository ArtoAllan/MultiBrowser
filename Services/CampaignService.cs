using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using MultiBrowser.Models.Campaigns;

namespace MultiBrowser.Services;

public class CampaignService
{
    private const string FileName = "campaigns.json";
    private readonly string _filePath;
    private CampaignDatabase _database;

    public CampaignService()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dir = Path.Combine(appData, "MultiBrowser", "Data");
        Directory.CreateDirectory(dir);
        _filePath = Path.Combine(dir, FileName);
        
        LoadDatabase();
    }

    public void Reload() => LoadDatabase();

    public List<BrandCampaign> GetAllCampaigns() => _database.Campaigns;

    public void SaveCampaign(BrandCampaign campaign)
    {
        var existing = _database.Campaigns.FirstOrDefault(c => c.Id == campaign.Id);
        if (existing != null)
        {
            var index = _database.Campaigns.IndexOf(existing);
            _database.Campaigns[index] = campaign;
        }
        else
        {
            _database.Campaigns.Add(campaign);
        }
        SaveDatabase();
    }

    public void DeleteCampaign(string id)
    {
        var campaign = _database.Campaigns.FirstOrDefault(c => c.Id == id);
        if (campaign != null)
        {
            _database.Campaigns.Remove(campaign);
            SaveDatabase();
        }
    }

    public BrandCampaign GetOrCreateBrand(string brandName, string domain = "")
    {
        if (string.IsNullOrWhiteSpace(brandName)) brandName = "Unknown";
        string search = brandName.ToLower().Trim();
        
        // 1. Exact Name match
        var campaign = _database.Campaigns.FirstOrDefault(c => 
            c.Name.Equals(brandName, StringComparison.OrdinalIgnoreCase));
        if (campaign != null) return campaign;

        // 2. Exact Domain match
        if (!string.IsNullOrEmpty(domain))
        {
            campaign = _database.Campaigns.FirstOrDefault(c => 
                !string.IsNullOrEmpty(c.Domain) && c.Domain.Equals(domain, StringComparison.OrdinalIgnoreCase));
            if (campaign != null) return campaign;
        }

        // 3. Keyword match (check if search string is in keywords)
        campaign = _database.Campaigns.FirstOrDefault(c => 
            c.MatchKeywords != null && c.MatchKeywords.Any(k => k.Equals(search, StringComparison.OrdinalIgnoreCase)));
        if (campaign != null) return campaign;

        // 4. Fuzzy match: Clean both and compare
        // e.g. "Nordic Nature" vs "www.nordicnature.dk"
        string cleanSearch = search.Replace(" ", "").Replace("www.", "").Replace(".dk", "").Replace(".com", "").Replace(".net", "");
        if (cleanSearch.Length > 3) // Only fuzzy match if name is long enough
        {
            campaign = _database.Campaigns.FirstOrDefault(c => {
                string cleanCName = c.Name.ToLower().Replace(" ", "").Replace("www.", "").Replace(".dk", "").Replace(".com", "").Replace(".net", "");
                return !string.IsNullOrEmpty(cleanCName) && (cleanCName.Contains(cleanSearch) || cleanSearch.Contains(cleanCName));
            });
            if (campaign != null) return campaign;
        }

        // 5. Create new if still not found
        campaign = new BrandCampaign
        {
            Name = brandName,
            Domain = domain,
            MatchKeywords = new List<string> { search }
        };
        _database.Campaigns.Add(campaign);
        SaveDatabase();
        
        return campaign;
    }

    private void LoadDatabase()
    {
        if (File.Exists(_filePath))
        {
            try
            {
                var json = File.ReadAllText(_filePath);
                _database = JsonSerializer.Deserialize<CampaignDatabase>(json) ?? new CampaignDatabase();
            }
            catch
            {
                _database = new CampaignDatabase();
            }
        }
        else
        {
            _database = new CampaignDatabase();
        }
    }

    private void SaveDatabase()
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        var json = JsonSerializer.Serialize(_database, options);
        File.WriteAllText(_filePath, json);
    }
}
