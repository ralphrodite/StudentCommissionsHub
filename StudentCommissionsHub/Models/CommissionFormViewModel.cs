using System.ComponentModel.DataAnnotations;

namespace StudentCommissionsHub.Models;

// The fields a client fills in on the Create Commission and Edit Commission forms.
// ClientId and Status are not here: the controller sets them.
public class CommissionFormViewModel
{
    public int CommissionRequestId { get; set; }
    public int ServiceId { get; set; }

    [Required, StringLength(2000)]
    [Display(Name = "Scope of work")]
    public string Scope { get; set; } = string.Empty;

    [Display(Name = "Budget (₱)")]
    [Range(0, 1000000)]
    public decimal Budget { get; set; }

    [DataType(DataType.Date)]
    public DateTime Deadline { get; set; } = DateTime.Today.AddDays(7);

    // Shown on the form so the client knows what they are requesting. Not saved.
    public string? ServiceTitle { get; set; }
    public string? FreelancerName { get; set; }
    public decimal StartingPrice { get; set; }
}