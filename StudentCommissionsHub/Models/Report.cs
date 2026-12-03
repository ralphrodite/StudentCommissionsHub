using System.ComponentModel.DataAnnotations;

namespace StudentCommissionsHub.Models;

// A report is about a service listing, a user, or both.
public class Report
{
    public int ReportId { get; set; }

    public string ReporterId { get; set; } = string.Empty;
    public ApplicationUser? Reporter { get; set; }

    public int? ReportedServiceId { get; set; }
    public Service? ReportedService { get; set; }

    public string? ReportedUserId { get; set; }
    public ApplicationUser? ReportedUser { get; set; }

    [Required, StringLength(100)]
    public string Reason { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Details { get; set; }

    public ReportStatus Status { get; set; } = ReportStatus.Open;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}