using System.ComponentModel.DataAnnotations;

namespace StudentCommissionsHub.Models;

// The fields on the Report a Problem page. A report is about a listing (ServiceId) or a user (UserId).
public class ReportFormViewModel
{
    public int? ServiceId { get; set; }

    public string? UserId { get; set; }

    [Required(ErrorMessage = "Please choose a reason.")]
    [StringLength(100)]
    public string Reason { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Details")]
    public string? Details { get; set; }

    // Shown on the page only, e.g. "the user Juan Dela Cruz". Filled in by the controller.
    public string? TargetDescription { get; set; }
}
