using System.ComponentModel.DataAnnotations;

namespace StudentCommissionsHub.Models;

public class Category
{
    public int CategoryId { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Description { get; set; }

    public ICollection<Service> Services { get; set; } = new List<Service>();
}