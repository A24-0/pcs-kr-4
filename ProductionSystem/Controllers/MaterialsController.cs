using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionSystem.Data;
using ProductionSystem.Models;

namespace ProductionSystem.Controllers;

public class MaterialsController(ProductionDbContext db) : Controller
{
    private const string DuplicateMaterialMsg = "Материал с таким названием уже существует.";

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var list = await db.Materials.AsNoTracking().OrderBy(m => m.Name).ToListAsync(ct);
        return View(list);
    }

    [HttpGet]
    public IActionResult Create() => View(new Material());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Material model, CancellationToken ct)
    {
        model.Name = model.Name?.Trim() ?? string.Empty;
        model.UnitOfMeasure = model.UnitOfMeasure?.Trim() ?? "шт";
        TryValidateModel(model);
        if (!ModelState.IsValid) return View(model);
        if (await ProductionNameUniqueness.IsMaterialNameTakenAsync(db, model.Name, null, ct))
        {
            ModelState.AddModelError(nameof(Material.Name), DuplicateMaterialMsg);
            return View(model);
        }

        db.Materials.Add(model);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (DbConstraint.IsUniqueViolation(ex))
        {
            ModelState.AddModelError(nameof(Material.Name), DuplicateMaterialMsg);
            return View(model);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var m = await db.Materials.FindAsync([id], ct);
        return m == null ? NotFound() : View(m);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Material model, CancellationToken ct)
    {
        if (id != model.Id) return BadRequest();
        var entity = await db.Materials.FindAsync([id], ct);
        if (entity == null) return NotFound();

        model.Name = model.Name?.Trim() ?? string.Empty;
        model.UnitOfMeasure = model.UnitOfMeasure?.Trim() ?? "шт";
        TryValidateModel(model);
        if (!ModelState.IsValid) return View(model);
        if (await ProductionNameUniqueness.IsMaterialNameTakenAsync(db, model.Name, id, ct))
        {
            ModelState.AddModelError(nameof(Material.Name), DuplicateMaterialMsg);
            return View(model);
        }

        entity.Name = model.Name;
        entity.Quantity = model.Quantity;
        entity.UnitOfMeasure = model.UnitOfMeasure;
        entity.MinimalStock = model.MinimalStock;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (DbConstraint.IsUniqueViolation(ex))
        {
            ModelState.AddModelError(nameof(Material.Name), DuplicateMaterialMsg);
            return View(model);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Replenish(int id, decimal amount, CancellationToken ct)
    {
        var m = await db.Materials.FindAsync([id], ct);
        if (m == null) return NotFound();
        m.Quantity += amount;
        await db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickSet(int id, decimal quantity, CancellationToken ct)
    {
        var m = await db.Materials.FindAsync([id], ct);
        if (m == null) return NotFound();
        m.Quantity = quantity;
        await db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> LowStock(CancellationToken ct)
    {
        var list = await db.Materials.AsNoTracking()
            .Where(m => m.Quantity <= m.MinimalStock)
            .OrderBy(m => m.Name)
            .ToListAsync(ct);
        return View(list);
    }
}
