using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionSystem.Contracts;
using ProductionSystem.Data;
using ProductionSystem.Services;

namespace ProductionSystem.Controllers.Api;

[Route("api/calculate")]
[ApiController]
public class CalculateApiController(ProductionDbContext db, IProductionCalculator calc) : ControllerBase
{
    [HttpPost("production")]
    public async Task<IActionResult> Production([FromBody] ProductionCalcDto dto, [FromQuery] float? efficiency, CancellationToken ct)
    {
        var p = await db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == dto.ProductId, ct);
        if (p == null) return NotFound();
        var eff = efficiency ?? 1f;
        var minutes = calc.ComputeDurationMinutes(dto.Quantity, p.ProductionTimePerUnit, eff);
        var end = calc.ComputeEndDate(DateTime.UtcNow, dto.Quantity, p.ProductionTimePerUnit, eff);
        return Ok(new
        {
            minutes_total = minutes,
            estimated_end_utc = end,
            product = new { p.Id, p.Name, p.ProductionTimePerUnit, p.Category }
        });
    }

    [HttpPost("materials-needed")]
    public async Task<IActionResult> MaterialsNeeded([FromBody] ProductionCalcDto dto, CancellationToken ct)
    {
        var list = await db.ProductMaterials.AsNoTracking()
            .Where(pm => pm.ProductId == dto.ProductId)
            .Select(pm => new
            {
                pm.MaterialId,
                pm.Material.Name,
                Total = pm.QuantityNeeded * dto.Quantity,
                pm.Material.UnitOfMeasure
            })
            .ToListAsync(ct);
        return Ok(list);
    }
}
