namespace StudentCommissionsHub.Models;

// Data for the public home page: the search box (with the category chips) and the newest listings.
public class HomeViewModel
{
    public ServiceSearchViewModel Search { get; set; } = new();
    public List<Service> NewestListings { get; set; } = new();
}
