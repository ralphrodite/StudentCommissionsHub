using System.ComponentModel.DataAnnotations;

namespace StudentCommissionsHub.Models;

public class StatusLog
{
    public int StatusLogId { get; set; }

    public int CommissionRequestId { get; set; }
    public CommissionRequest? CommissionRequest { get; set; }

    public string ChangedById { get; set; } = string.Empty;
    public ApplicationUser? ChangedBy { get; set; }

    public CommissionStatus? OldStatus { get; set; }   // empty for the first log entry
    public CommissionStatus NewStatus { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }

    public DateTime ChangedAt { get; set; } = DateTime.Now;
}