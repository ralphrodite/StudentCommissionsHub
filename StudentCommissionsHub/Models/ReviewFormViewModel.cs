using System.ComponentModel.DataAnnotations;

namespace StudentCommissionsHub.Models;

// The fields on the Write a Review and Edit Review pages.
public class ReviewFormViewModel
{
    public int ReviewId { get; set; }

    public int CommissionRequestId { get; set; }

    [Required(ErrorMessage = "Please choose a rating.")]
    [Range(1, 5, ErrorMessage = "Please choose a rating from 1 to 5 stars.")]
    public int Rating { get; set; }

    [StringLength(1000)]
    [Display(Name = "Comment (optional)")]
    public string? Comment { get; set; }

    // Shown on the page only. Filled in by the controller, never read from the form.
    public string? ServiceTitle { get; set; }
    public string? FreelancerName { get; set; }
}
