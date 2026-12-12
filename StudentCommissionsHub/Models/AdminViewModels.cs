using System.ComponentModel.DataAnnotations;

namespace StudentCommissionsHub.Models;

// Data for the Admin Dashboard.
public class AdminDashboardViewModel
{
    public int StudentCount { get; set; }
    public int SuspendedCount { get; set; }
    public int ActiveListingCount { get; set; }
    public int HiddenListingCount { get; set; }
    public int OpenReportCount { get; set; }
    public int CommissionCount { get; set; }
    public int PendingCommissionCount { get; set; }
    public int CompletedCommissionCount { get; set; }
    public int ReviewCount { get; set; }
    public List<Report> RecentOpenReports { get; set; } = new();
}

// One row on the Manage Users page.
public class AdminUserRow
{
    public ApplicationUser User { get; set; } = null!;
    public int ListingCount { get; set; }
    public int OpenReportCount { get; set; }
}

// One row on the Manage Categories page.
public class AdminCategoryRow
{
    public Category Category { get; set; } = null!;
    public int ListingCount { get; set; }
}

// The fields for adding or editing a category.
public class CategoryFormViewModel
{
    public int CategoryId { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Description { get; set; }
}

// Data for the Manage Categories page: the list plus the "Add a category" form.
public class AdminCategoriesViewModel
{
    public List<AdminCategoryRow> Rows { get; set; } = new();
    public CategoryFormViewModel NewCategory { get; set; } = new();
}
