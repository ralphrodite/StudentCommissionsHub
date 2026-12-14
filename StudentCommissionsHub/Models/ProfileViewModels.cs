namespace StudentCommissionsHub.Models;

// Data for the My Account page: the student's own summary.
public class MyAccountViewModel
{
    public ApplicationUser Profile { get; set; } = null!;
    public int ListingCount { get; set; }
    public int RequestsSentCount { get; set; }
    public int IncomingPendingCount { get; set; }
    public int CompletedCount { get; set; }
    public int ReviewCount { get; set; }
    public double? AverageRating { get; set; }
}

// Data for the Public Account page that other users see.
public class PublicProfileViewModel
{
    public ApplicationUser Profile { get; set; } = null!;
    public bool IsOwnProfile { get; set; }
    public List<Service> Listings { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public double? AverageRating { get; set; }

    // Commissions this student finished as the freelancer.
    public int CompletedCount { get; set; }

    // Share of those finished on or before their deadline, from 0 to 1. Null when none are finished yet.
    public double? OnTimeRate { get; set; }

    // "Logo design, Video editing" becomes ["Logo design", "Video editing"].
    public string[] SkillList =>
        (Profile.Skills ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}