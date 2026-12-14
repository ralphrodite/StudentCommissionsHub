namespace StudentCommissionsHub.Models;

// Data for the My Listings page: the student's listings, with counts of the requests on them.
public class MyListingsViewModel
{
    public List<MyListingItem> Listings { get; set; } = new();

    // Which listings the page lists: "all", "shown" or "hidden".
    public string Show { get; set; } = "all";

    public int TotalCount { get; set; }
    public int ShownCount { get; set; }  // listings other students can see
    public int WaitingCount { get; set; }
    public int InProgressCount { get; set; }
    public int CompletedCount { get; set; }
}

// One listing on My Listings and the requests it has.
public class MyListingItem
{
    public Service Service { get; set; } = null!;
    public int Waiting { get; set; }     // Pending: waiting for the student to accept or decline
    public int InProgress { get; set; }  // Accepted or In Progress
    public int Completed { get; set; }
}
