using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionSystem.Data;
using ProductionSystem.Models;

namespace ProductionSystem.Controllers;

public class LinesController(ProductionDbContext db) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var lines = await db.ProductionLines.AsNoTracking()
            .OrderBy(l => l.Name)
            .ToListAsync(ct);
        var orders = await db.WorkOrders.AsNoTracking()
            .Include(o => o.Product)
            .Where(o => o.ProductionLineId != null)
            .ToListAsync(ct);
        ViewBag.Orders = orders.Where(o => o.Status is "Pending" or "InProgress").ToList();
        ViewBag.Schedule = orders
            .GroupBy(o => o.ProductionLineId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.StartDate).ToList());
        return View(lines);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, string status, CancellationToken ct)
    {
        var line = await db.ProductionLines.FindAsync([id], ct);
        if (line == null) return NotFound();
        if (status is "Active" or "Stopped")
            line.Status = status;
        await db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetEfficiency(int id, float efficiency, CancellationToken ct)
    {
        var line = await db.ProductionLines.FindAsync([id], ct);
        if (line == null) return NotFound();
        line.EfficiencyFactor = Math.Clamp(efficiency, 0.5f, 2.0f);
        await db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Stop(int id, CancellationToken ct)
    {
        var line = await db.ProductionLines.FindAsync([id], ct);
        if (line == null) return NotFound();
        line.Status = "Stopped";
        await db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignCurrent(int lineId, int? workOrderId, CancellationToken ct)
    {
        var line = await db.ProductionLines.FindAsync([lineId], ct);
        if (line == null) return NotFound();
        line.CurrentWorkOrderId = workOrderId;
        await db.SaveChangesAsync(ct);
        return RedirectToAction(nameof(Index));
    }
}
