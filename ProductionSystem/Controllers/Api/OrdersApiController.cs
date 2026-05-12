using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionSystem.Contracts;
using ProductionSystem.Data;
using ProductionSystem.Services;

namespace ProductionSystem.Controllers.Api;

[Route("api/orders")]
[ApiController]
public class OrdersApiController(ProductionDbContext db, IWorkOrderWorkflow workflow) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? status, [FromQuery] string? date, CancellationToken ct)
    {
        var q = db.WorkOrders.AsNoTracking().Include(o => o.Product).AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var s = status.Trim().ToLowerInvariant();
            q = s switch
            {
                "active" => q.Where(o => o.Status == "Pending" || o.Status == "InProgress"),
                "pending" => q.Where(o => o.Status == "Pending"),
                "inprogress" => q.Where(o => o.Status == "InProgress"),
                "completed" => q.Where(o => o.Status == "Completed"),
                "cancelled" => q.Where(o => o.Status == "Cancelled"),
                _ => q.Where(o => o.Status.ToLower() == s)
            };
        }

        if (string.Equals(date, "today", StringComparison.OrdinalIgnoreCase))
        {
            var today = DateTime.Today;
            q = q.Where(o => o.StartDate.Date == today);
        }

        var list = await q.OrderByDescending(o => o.Id).ToListAsync(ct);
        return Ok(list);
    }

    [HttpGet("{id:int}/details")]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var o = await db.WorkOrders.AsNoTracking()
            .Include(x => x.Product)
            .Include(x => x.ProductionLine)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (o == null) return NotFound();

        var mats = await db.ProductMaterials.AsNoTracking()
            .Where(pm => pm.ProductId == o.ProductId)
            .Select(pm => new
            {
                pm.MaterialId,
                pm.Material.Name,
                NeededTotal = pm.QuantityNeeded * o.Quantity,
                Unit = pm.Material.UnitOfMeasure
            })
            .ToListAsync(ct);

        return Ok(new { order = o, materials = mats });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] OrderCreateDto dto, CancellationToken ct)
    {
        var start = DateTime.UtcNow;
        var (order, err) = await workflow.CreateOrderAsync(dto.ProductId, dto.Quantity, dto.LineId, start, ct);
        return err != null ? BadRequest(new { error = err }) : CreatedAtAction(nameof(Details), new { id = order!.Id }, order);
    }

    [HttpPut("{id:int}/progress")]
    public async Task<IActionResult> Progress(int id, [FromBody] OrderProgressDto dto, CancellationToken ct)
    {
        var ok = await workflow.UpdateProgressAsync(id, dto.Percent, ct);
        return ok ? Ok() : NotFound();
    }

    [HttpPut("{id:int}/dates")]
    public async Task<IActionResult> Reschedule(int id, [FromBody] OrderRescheduleDto dto, CancellationToken ct)
    {
        var ok = await workflow.RescheduleOrderAsync(id, dto.EstimatedEnd, ct);
        return ok ? Ok() : NotFound();
    }

    [HttpPost("{id:int}/start")]
    public async Task<IActionResult> Start(int id, CancellationToken ct)
    {
        var ok = await workflow.StartProductionAsync(id, ct);
        return ok ? Ok() : BadRequest();
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        var ok = await workflow.CancelOrderAsync(id, ct);
        return ok ? Ok() : BadRequest();
    }
}
