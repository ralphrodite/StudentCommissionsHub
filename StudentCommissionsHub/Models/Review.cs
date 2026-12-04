using System.ComponentModel.DataAnnotations;

namespace StudentCommissionsHub.Models;

// One-way reviews: only the client reviews the freelancer, once per completed commission.
public class Review
{
    public int ReviewId { get; set; }

    public int CommissionRequestId { get; set; }
    public CommissionRequest? CommissionRequest { get; set; }

    public string ReviewerId { get; set; } = string.Empty;   // the client
    public ApplicationUser? Reviewer { get; set; }

    public string RevieweeId { get; set; } = string.Empty;   // the freelancer
    public ApplicationUser? Reviewee { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; }

    [StringLength(1000)]
    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}