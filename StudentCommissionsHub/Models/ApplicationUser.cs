using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace StudentCommissionsHub.Models;

// The Users table. Identity already gives us Id, Email, UserName and PasswordHash.
public class ApplicationUser : IdentityUser
{
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Program { get; set; }

    [Range(1, 5)]
    public int? YearLevel { get; set; }

    [StringLength(500)]
    public string? Bio { get; set; }

    [StringLength(300)]
    public string? Skills { get; set; }

    [StringLength(300), Url]
    public string? PortfolioUrl { get; set; }

    public bool IsSuspended { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<Service> Services { get; set; } = new List<Service>();
    public ICollection<CommissionRequest> CommissionRequests { get; set; } = new List<CommissionRequest>();
    public ICollection<Review> ReviewsReceived { get; set; } = new List<Review>();
}