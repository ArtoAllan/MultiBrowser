using System;

namespace MultiBrowser.Models.Campaigns;

public class ReviewItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public string ReviewerName { get; set; } = "";
    public int StartRating { get; set; } = 5;
    
    // Status tracking
    public string Status { get; set; } = "Pending"; // Pending, Used, Skipped
    public DateTime? UsedDate { get; set; }
    public string? UsedByProfileId { get; set; }

    public override string ToString() => $"{Title} ({Status})";
}
