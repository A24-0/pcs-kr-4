using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionSystem.Data;
using ProductionSystem.Models;

namespace ProductionSystem.Controllers;

public class ProductsController(ProductionDbContext db) : Controller
{
    private const string DuplicateProductMsg = "Изделие с таким названием уже существует.";

    public async Task<IActionResult> Index(string? category, string? q, CancellationToken ct)
    {
        var query = db.Products.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category == category);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var t = q.Trim();
            query = query.Where(p => p.Name.Contains(t) || (p.Description != null && p.Description.Contains(t)));
        }

        ViewBag.Categories = await db.Products.AsNoTracking().Select(p => p.Category).Distinct().OrderBy(c => c).ToListAsync(ct);
        ViewBag.Category = category;
        ViewBag.Query = q;
        return View(await query.OrderBy(p => p.Name).ToListAsync(ct));
    }

    [HttpGet]
    public IActionResult Create() => View(new Product { Specifications = "{}", Category = "Общее" });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Product model, CancellationToken ct)
    {
        model.Name = model.Name?.Trim() ?? string.Empty;
        model.Category = model.Category?.Trim() ?? "Общее";
        TryValidateModel(model);
        if (!ModelState.IsValid) return View(model);
        if (await ProductionNameUniqueness.IsProductNameTakenAsync(db, model.Name, null, ct))
        {
            ModelState.AddModelError(nameof(Product.Name), DuplicateProductMsg);
            return View(model);
        }

        db.Products.Add(model);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (DbConstraint.IsUniqueViolation(ex))
        {
            ModelState.AddModelError(nameof(Product.Name), DuplicateProductMsg);
            return View(model);
        }

        return RedirectToAction(nameof(Materials), new { id = model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var p = await db.Products.FindAsync([id], ct);
        return p == null ? NotFound() : View(p);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Product model, CancellationToken ct)
    {
        if (id != model.Id) return BadRequest();
        var entity = await db.Products.FindAsync([id], ct);
        if (entity == null) return NotFound();

        model.Name = model.Name?.Trim() ?? string.Empty;
        model.Category = model.Category?.Trim() ?? "Общее";
        TryValidateModel(model);
        if (!ModelState.IsValid) return View(model);
        if (await ProductionNameUniqueness.IsProductNameTakenAsync(db, model.Name, id, ct))
        {
            ModelState.AddModelError(nameof(Product.Name), DuplicateProductMsg);
            return View(model);
        }

        entity.Name = model.Name;
        entity.Description = model.Description;
        entity.Specifications = string.IsNullOrWhiteSpace(model.Specifications) ? "{}" : model.Specifications;
        entity.Category = model.Category;
        entity.MinimalStock = model.MinimalStock;
        entity.ProductionTimePerUnit = model.ProductionTimePerUnit;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (DbConstraint.IsUniqueViolation(ex))
        {
            ModelState.AddModelError(nameof(Product.Name), DuplicateProductMsg);
            return View(model);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Materials(int id, CancellationToken ct)
    {
        var p = await db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p == null) return NotFound();
        var links = await db.ProductMaterials.Include(pm => pm.Material).Where(pm => pm.ProductId == id).ToListAsync(ct);
        var allMaterials = await db.Materials.AsNoTracking().OrderBy(m => m.Name).ToListAsync(ct);
        ViewBag.Product = p;
        ViewBag.AllMaterials = allMaterials;
        return View(links);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMaterial(int productId, int materialId, decimal quantityNeeded, CancellationToken ct)
    {
        if (quantityNeeded <= 0) return RedirectToAction(nameof(Materials), new { id = productId });
        var exists = await db.ProductMaterials.AnyAsync(pm => pm.ProductId == productId && pm.MaterialId == materialId, ct);
        if (!exists)
            db.ProductMaterials.Add(new ProductMaterial { ProductId = productId, MaterialId = materialId, QuantityNeeded = quantityNeeded });
        await db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(Materials), new { id = productId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveMaterial(int productId, int materialId, CancellationToken ct)
    {
        var link = await db.ProductMaterials.FirstOrDefaultAsync(pm => pm.ProductId == productId && pm.MaterialId == materialId, ct);
        if (link != null)
        {
            db.ProductMaterials.Remove(link);
            await db.SaveChangesAsync(ct);
        }

        return RedirectToAction(nameof(Materials), new { id = productId });
    }
}
