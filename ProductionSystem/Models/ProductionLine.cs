using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ProductionSystem.Models;

public class ProductionLine
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(32)]
    public string Status { get; set; } = "Stopped";

    public float EfficiencyFactor { get; set; } = 1f;

    public int? CurrentWorkOrderId { get; set; }

    [ValidateNever]
    public ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();
}
