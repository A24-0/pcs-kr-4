using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionSystem.Data;
using ProductionSystem.Services;

namespace ProductionSystem.Controllers;

public class OrdersController(ProductionDbContext db, IWorkOrderWorkflow workflow) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var list = await db.WorkOrders.AsNoTracking()
            .Include(o => o.Product)
            .Include(o => o.ProductionLine)
            .OrderByDescending(o => o.Id)
            .ToListAsync(ct);
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        ViewBag.Products = await db.Products.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct);
        ViewBag.Lines = await db.ProductionLines.AsNoTracking()
            .Where(l => l.Status == "Active" && l.CurrentWorkOrderId == null)
            .OrderBy(l => l.Name)
            .ToListAsync(ct);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int ProductId, int Quantity, int? LineId, CancellationToken ct)
    {
        var start = DateTime.UtcNow;
        var (order, err) = await workflow.CreateOrderAsync(ProductId, Quantity, LineId, start, ct);
        if (err != null)
        {
            ModelState.AddModelError(string.Empty, err);
            ViewBag.Products = await db.Products.AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct);
            ViewBag.Lines = await db.ProductionLines.AsNoTracking()
                .Where(l => l.Status == "Active" && l.CurrentWorkOrderId == null)
                .OrderBy(l => l.Name)
                .ToListAsync(ct);
            return View();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(int id, CancellationToken ct)
    {
        await workflow.StartProductionAsync(id, ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, string? returnUrl, CancellationToken ct)
    {
        await workflow.UpdateProgressAsync(id, 100, ct);
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        await workflow.CancelOrderAsync(id, ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(int id, DateTime newEnd, CancellationToken ct)
    {
        await workflow.RescheduleOrderAsync(id, newEnd, ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var o = await db.WorkOrders.AsNoTracking()
            .Include(x => x.Product)
            .Include(x => x.ProductionLine)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        return o == null ? NotFound() : View(o);
    }
}
