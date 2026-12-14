namespace StudentCommissionsHub.Models;

// Data for the search box at the top of Home and Browse Services, and for the Browse results.
public class ServiceSearchViewModel
{
    public string? Keyword { get; set; }
    public int? CategoryId { get; set; }
    public decimal? MaxPrice { get; set; }

    // Only listings that can be delivered within this many days.
    public int? MaxDays { get; set; }

    // The right end of the budget slider. Sliding all the way right means "any budget".
    public decimal BudgetCap { get; set; } = 1000;

    public List<Category> Categories { get; set; } = new();
    public List<Service> Results { get; set; } = new();

    // Star ratings of the freelancers in Results, for the listing cards.
    public Dictionary<string, RatingSummary> Ratings { get; set; } = new();

    // The choices in the "Need it in" menu: days, and what the menu shows.
    public static readonly (int Days, string Label)[] DeliveryChoices =
    {
        (1, "1 day"), (3, "3 days"), (7, "1 week"), (14, "2 weeks"), (30, "1 month")
    };

    // The slider goes up to the highest starting price, rounded up to the next ₱500 (at least ₱1,000).
    public static decimal BudgetCapFor(decimal? highestPrice)
    {
        return Math.Max(1000, Math.Ceiling((highestPrice ?? 0) / 500) * 500);
    }
}
