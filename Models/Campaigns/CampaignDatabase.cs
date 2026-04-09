using System.Collections.Generic;

namespace MultiBrowser.Models.Campaigns;

public class CampaignDatabase
{
    // Key = BrandId (or simpler: just a list of campaigns)
    public List<BrandCampaign> Campaigns { get; set; } = new();
}
