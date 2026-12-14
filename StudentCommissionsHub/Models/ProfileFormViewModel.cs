using System.ComponentModel.DataAnnotations;

namespace StudentCommissionsHub.Models;

// The fields a student can change on the Edit Profile page.
// Skills and the portfolio link are here too, so one page replaces Manage Skill and Portfolio Management.
public class ProfileFormViewModel
{
    [Required, StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your program.")]
    [StringLength(100)]
    public string? Program { get; set; }

    [Required(ErrorMessage = "Choose your year level.")]
    [Range(1, 5)]
    [Display(Name = "Year level")]
    public int? YearLevel { get; set; }

    [StringLength(500)]
    public string? Bio { get; set; }

    [StringLength(300)]
    [Display(Name = "Skills (separate with commas)")]
    public string? Skills { get; set; }

    [StringLength(300), Url]
    [Display(Name = "Portfolio link")]
    public string? PortfolioUrl { get; set; }
}