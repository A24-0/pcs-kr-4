using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionSystem.Contracts;
using ProductionSystem.Data;
using ProductionSystem.Models;

namespace ProductionSystem.Controllers.Api;

[Route("api/materials")]
[ApiController]
public class MaterialsApiController(ProductionDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery(Name = "low_stock")] bool? lowStock, CancellationToken ct)
    {
        var q = db.Materials.AsNoTracking().AsQueryable();
        if (lowStock == true)
            q = q.Where(m => m.Quantity <= m.MinimalStock);
        var list = await q.OrderBy(m => m.Name).ToListAsync(ct);
        return Ok(list);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var m = await db.Materials.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return m == null ? NotFound() : Ok(m);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] MaterialCreateDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Name)) return BadRequest("name required");
        var name = dto.Name.Trim();
        if (await ProductionNameUniqueness.IsMaterialNameTakenAsync(db, name, null, ct))
            return Conflict(new { error = "material name already exists" });
        var entity = new Material
        {
            Name = name,
            Quantity = dto.Quantity,
            UnitOfMeasure = string.IsNullOrWhiteSpace(dto.Unit) ? "шт" : dto.Unit.Trim(),
            MinimalStock = dto.MinStock
        };
        db.Materials.Add(entity);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (DbConstraint.IsUniqueViolation(ex))
        {
            return Conflict(new { error = "material name already exists" });
        }

        return CreatedAtAction(nameof(Get), new { id = entity.Id }, entity);
    }

    [HttpPut("{id:int}/stock")]
    public async Task<IActionResult> UpdateStock(int id, [FromBody] StockUpdateDto dto, CancellationToken ct)
    {
        var m = await db.Materials.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (m == null) return NotFound();
        m.Quantity = dto.Amount;
        await db.SaveChangesAsync(ct);
        return Ok(m);
    }

    [HttpPatch("{id:int}/adjust")]
    public async Task<IActionResult> AdjustStock(int id, [FromBody] StockUpdateDto delta, CancellationToken ct)
    {
        var m = await db.Materials.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (m == null) return NotFound();
        m.Quantity += delta.Amount;
        await db.SaveChangesAsync(ct);
        return Ok(m);
    }
}
