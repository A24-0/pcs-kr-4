using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ProductionSystem.Models;

public class Product
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? Description { get; set; }

    [StringLength(8000)]
    public string Specifications { get; set; } = "{}";

    [Required, StringLength(120)]
    public string Category { get; set; } = "Общее";

    public int MinimalStock { get; set; }
    public int ProductionTimePerUnit { get; set; }

    [ValidateNever]
    public ICollection<ProductMaterial> ProductMaterials { get; set; } = new List<ProductMaterial>();

    [ValidateNever]
    public ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();
}
