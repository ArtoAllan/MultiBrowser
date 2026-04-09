using System;
using System.Collections.Generic;

namespace MultiBrowser.Models.Campaigns;

public class BrandCampaign
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = ""; // e.g. "NordicNature"
    public string Domain { get; set; } = ""; // e.g. "nordicnature.dk"
    
    // Keywords to match from email (e.g. "del din oplevelse med nordicnature")
    public List<string> MatchKeywords { get; set; } = new();
    
    // The pool of reviews
    public List<ReviewItem> Reviews { get; set; } = new();

    public override string ToString() => $"{Name} ({Reviews.Count} reviews)";
}
