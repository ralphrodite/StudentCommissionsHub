using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace StudentCommissionsHub.Models;

public class Service
{
    public int ServiceId { get; set; }

    public string FreelancerId { get; set; } = string.Empty;
    public ApplicationUser? Freelancer { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    [Required, StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Precision(10, 2), Range(0, 1000000)]
    public decimal StartingPrice { get; set; }

    [Range(1, 365)]
    public int TurnaroundDays { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<CommissionRequest> CommissionRequests { get; set; } = new List<CommissionRequest>();
}