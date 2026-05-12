using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionSystem.Contracts;
using ProductionSystem.Data;

namespace ProductionSystem.Controllers.Api;

[Route("api/lines")]
[ApiController]
public class LinesApiController(ProductionDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] bool? available, CancellationToken ct)
    {
        var q = db.ProductionLines.AsNoTracking().AsQueryable();
        if (available == true)
            q = q.Where(l => l.Status == "Active" && l.CurrentWorkOrderId == null);
        return Ok(await q.OrderBy(l => l.Name).ToListAsync(ct));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var l = await db.ProductionLines.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return l == null ? NotFound() : Ok(l);
    }

    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, [FromBody] LineStatusDto dto, CancellationToken ct)
    {
        var l = await db.ProductionLines.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (l == null) return NotFound();
        l.Status = dto.Status is "Active" or "Stopped" ? dto.Status : l.Status;
        await db.SaveChangesAsync(ct);
        return Ok(l);
    }

    [HttpPut("{id:int}/efficiency")]
    public async Task<IActionResult> SetEfficiency(int id, [FromBody] LineEfficiencyDto dto, CancellationToken ct)
    {
        var l = await db.ProductionLines.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (l == null) return NotFound();
        l.EfficiencyFactor = Math.Clamp(dto.Efficiency, 0.5f, 2.0f);
        await db.SaveChangesAsync(ct);
        return Ok(l);
    }

    [HttpGet("{id:int}/schedule")]
    public async Task<IActionResult> Schedule(int id, CancellationToken ct)
    {
        if (!await db.ProductionLines.AnyAsync(l => l.Id == id, ct)) return NotFound();
        var orders = await db.WorkOrders.AsNoTracking()
            .Where(o => o.ProductionLineId == id)
            .OrderBy(o => o.StartDate)
            .Select(o => new { o.Id, o.ProductId, o.Quantity, o.Status, o.StartDate, o.EstimatedEndDate, o.ProgressPercent })
            .ToListAsync(ct);
        return Ok(orders);
    }
}
