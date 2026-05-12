using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionSystem.Contracts;
using ProductionSystem.Data;
using ProductionSystem.Models;

namespace ProductionSystem.Controllers.Api;

[Route("api/products")]
[ApiController]
public class ProductsApiController(ProductionDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? category, CancellationToken ct)
    {
        var q = db.Products.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(category))
            q = q.Where(p => p.Category == category);
        return Ok(await q.OrderBy(p => p.Name).ToListAsync(ct));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var p = await db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return p == null ? NotFound() : Ok(p);
    }

    [HttpGet("{id:int}/materials")]
    public async Task<IActionResult> Materials(int id, CancellationToken ct)
    {
        if (!await db.Products.AnyAsync(p => p.Id == id, ct)) return NotFound();
        var list = await db.ProductMaterials.AsNoTracking()
            .Where(pm => pm.ProductId == id)
            .Include(pm => pm.Material)
            .Select(pm => new { pm.MaterialId, pm.Material.Name, pm.QuantityNeeded, Unit = pm.Material.UnitOfMeasure })
            .ToListAsync(ct);
        return Ok(list);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ProductCreateDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Name)) return BadRequest();
        var name = dto.Name.Trim();
        if (await ProductionNameUniqueness.IsProductNameTakenAsync(db, name, null, ct))
            return Conflict(new { error = "product name already exists" });
        var p = new Product
        {
            Name = name,
            ProductionTimePerUnit = dto.ProdTime,
            Category = string.IsNullOrWhiteSpace(dto.Category) ? "Общее" : dto.Category.Trim(),
            Description = dto.Description,
            Specifications = string.IsNullOrWhiteSpace(dto.Specifications) ? "{}" : dto.Specifications
        };
        db.Products.Add(p);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (DbConstraint.IsUniqueViolation(ex))
        {
            return Conflict(new { error = "product name already exists" });
        }

        return CreatedAtAction(nameof(Get), new { id = p.Id }, p);
    }

    [HttpGet("categories")]
    public async Task<IActionResult> Categories(CancellationToken ct)
    {
        var c = await db.Products.AsNoTracking().Select(p => p.Category).Distinct().OrderBy(x => x).ToListAsync(ct);
        return Ok(c);
    }
}
