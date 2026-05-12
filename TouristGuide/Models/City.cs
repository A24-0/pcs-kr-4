using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace TouristGuide.Models;

public class City
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(120)]
    public string Region { get; set; } = string.Empty;

    public int Population { get; set; }

    [StringLength(8000)]
    public string? History { get; set; }

    [StringLength(500)]
    public string? CoatOfArmsUrl { get; set; }

    [StringLength(500)]
    public string? PhotoUrl { get; set; }

    [ValidateNever]
    public ICollection<Attraction> Attractions { get; set; } = new List<Attraction>();
}
