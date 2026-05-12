using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ProductionSystem.Models;

public class ProductMaterial
{
    public int ProductId { get; set; }

    [ValidateNever]
    public Product Product { get; set; } = null!;

    public int MaterialId { get; set; }

    [ValidateNever]
    public Material Material { get; set; } = null!;

    [Column(TypeName = "decimal(18,4)")]
    public decimal QuantityNeeded { get; set; }
}
