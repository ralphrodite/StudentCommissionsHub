using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace StudentCommissionsHub.Models;

// A request is also the project being tracked. The freelancer is Service.FreelancerId.
public class CommissionRequest
{
    public int CommissionRequestId { get; set; }

    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    public string ClientId { get; set; } = string.Empty;
    public ApplicationUser? Client { get; set; }

    [Required, StringLength(2000)]
    public string Scope { get; set; } = string.Empty;

    [Precision(10, 2), Range(0, 1000000)]
    public decimal Budget { get; set; }

    [DataType(DataType.Date)]
    public DateTime Deadline { get; set; }

    public CommissionStatus Status { get; set; } = CommissionStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<StatusLog> StatusLogs { get; set; } = new List<StatusLog>();
    public Review? Review { get; set; }
}