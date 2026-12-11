namespace StudentCommissionsHub.Models;

// Data for the public home page: the categories and the newest listings.
public class HomeViewModel
{
    public List<HomeCategoryItem> Categories { get; set; } = new();
    public List<Service> NewestListings { get; set; } = new();
}

public class HomeCategoryItem
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int ListingCount { get; set; }
}
