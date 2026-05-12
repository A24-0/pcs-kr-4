using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ProductionSystem.Models;

public class WorkOrder
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    [ValidateNever]
    public Product Product { get; set; } = null!;

    public int? ProductionLineId { get; set; }

    [ValidateNever]
    public ProductionLine? ProductionLine { get; set; }

    public int Quantity { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EstimatedEndDate { get; set; }

    [Required, StringLength(32)]
    public string Status { get; set; } = "Pending";

    public int ProgressPercent { get; set; }
}
