using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace StudentCommissionsHub.Models;

// The fields a student fills in on the Create Listing and Edit Listing forms.
// FreelancerId is not here, so nobody can post a listing under another user's name.
public class ServiceFormViewModel
{
    public int ServiceId { get; set; }

    [Display(Name = "Category")]
    [Range(1, int.MaxValue, ErrorMessage = "Choose a category.")]
    public int CategoryId { get; set; }

    [Required, StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Starting price (₱)")]
    [Range(0, 1000000)]
    public decimal StartingPrice { get; set; }

    [Display(Name = "Turnaround (days)")]
    [Range(1, 365)]
    public int TurnaroundDays { get; set; } = 7;

    [Display(Name = "Show this listing to other users")]
    public bool IsActive { get; set; } = true;

    public SelectList? Categories { get; set; }
}