using Microsoft.AspNetCore.Mvc.Rendering;

namespace StudentCommissionsHub.Models;

// Data for the Search Services page: the filters the user typed and the listings that match.
public class ServiceSearchViewModel
{
    public string? Keyword { get; set; }
    public int? CategoryId { get; set; }
    public decimal? MaxPrice { get; set; }

    public List<Service> Results { get; set; } = new();
    public SelectList? Categories { get; set; }
}