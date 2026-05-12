using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace TouristGuide.Models;

public class Attraction
{
    public int Id { get; set; }

    public int CityId { get; set; }

    [ValidateNever]
    public City City { get; set; } = null!;

    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(8000)]
    public string? History { get; set; }

    [StringLength(500)]
    public string? PhotoUrl { get; set; }

    [StringLength(500)]
    public string? OpeningHours { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? VisitCost { get; set; }

    [StringLength(400)]
    public string? ShortDescription { get; set; }
}
