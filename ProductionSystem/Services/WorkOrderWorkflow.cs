using Microsoft.EntityFrameworkCore;
using ProductionSystem.Data;
using ProductionSystem.Models;

namespace ProductionSystem.Services;

public interface IWorkOrderWorkflow
{
    Task<(WorkOrder? Order, string? Error)> CreateOrderAsync(int productId, int quantity, int? lineId, DateTime start, CancellationToken ct = default);
    Task<string?> ValidateMaterialsAsync(int productId, int quantity, CancellationToken ct = default);
    Task<bool> StartProductionAsync(int orderId, CancellationToken ct = default);
    Task<bool> CancelOrderAsync(int orderId, CancellationToken ct = default);
    Task<bool> UpdateProgressAsync(int orderId, int percent, CancellationToken ct = default);
    Task<bool> RescheduleOrderAsync(int orderId, DateTime newEnd, CancellationToken ct = default);
}

public class WorkOrderWorkflow(
    ProductionDbContext db,
    IProductionCalculator calc) : IWorkOrderWorkflow
{
    public async Task<string?> ValidateMaterialsAsync(int productId, int quantity, CancellationToken ct = default)
    {
        var reqs = await db.ProductMaterials.AsNoTracking()
            .Where(pm => pm.ProductId == productId)
            .Select(pm => new { pm.MaterialId, pm.QuantityNeeded, Name = pm.Material.Name, Stock = pm.Material.Quantity })
            .ToListAsync(ct);

        foreach (var r in reqs)
        {
            var need = r.QuantityNeeded * quantity;
            if (need > r.Stock)
                return $"Недостаточно материала «{r.Name}»: нужно {need}, на складе {r.Stock}.";
        }

        return null;
    }

    public async Task<(WorkOrder? Order, string? Error)> CreateOrderAsync(int productId, int quantity, int? lineId, DateTime start, CancellationToken ct = default)
    {
        var product = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId, ct);
        if (product == null) return (null, "Продукт не найден");

        var err = await ValidateMaterialsAsync(productId, quantity, ct);
        if (err != null) return (null, err);

        float eff = 1f;
        ProductionLine? line = null;
        if (lineId is int lid)
        {
            line = await db.ProductionLines.FirstOrDefaultAsync(l => l.Id == lid, ct);
            if (line == null) return (null, "Линия не найдена");
            if (line.Status != "Active") return (null, "Линия не активна");
            if (line.CurrentWorkOrderId != null) return (null, "На линии уже есть текущий заказ");
            eff = line.EfficiencyFactor <= 0 ? 1f : line.EfficiencyFactor;
        }

        var end = calc.ComputeEndDate(start, quantity, product.ProductionTimePerUnit, eff);

        var order = new WorkOrder
        {
            ProductId = productId,
            ProductionLineId = lineId,
            Quantity = quantity,
            StartDate = start,
            EstimatedEndDate = end,
            Status = "Pending",
            ProgressPercent = 0
        };

        db.WorkOrders.Add(order);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return (null, "Не удалось сохранить заказ. Повторите попытку.");
        }

        return (order, null);
    }

    public async Task<bool> StartProductionAsync(int orderId, CancellationToken ct = default)
    {
        var order = await db.WorkOrders.Include(o => o.Product).Include(o => o.ProductionLine)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order == null) return false;
        if (order.Status is "Completed" or "Cancelled") return false;
        if (order.Status == "InProgress") return true;

        if (order.ProductionLineId is int lid)
        {
            var line = await db.ProductionLines.FirstOrDefaultAsync(l => l.Id == lid, ct);
            if (line == null) return false;
            line.CurrentWorkOrderId = order.Id;
            line.Status = "Active";
        }

        order.Status = "InProgress";
        order.ProgressPercent = Math.Max(order.ProgressPercent, 1);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> CancelOrderAsync(int orderId, CancellationToken ct = default)
    {
        var order = await db.WorkOrders.FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order == null || order.Status == "Completed") return false;

        if (order.ProductionLineId is int lid)
        {
            var line = await db.ProductionLines.FirstOrDefaultAsync(l => l.Id == lid, ct);
            if (line?.CurrentWorkOrderId == order.Id)
                line.CurrentWorkOrderId = null;
        }

        order.Status = "Cancelled";
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> UpdateProgressAsync(int orderId, int percent, CancellationToken ct = default)
    {
        var order = await db.WorkOrders.FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order == null) return false;
        if (order.Status is "Completed" or "Cancelled") return false;

        order.ProgressPercent = Math.Clamp(percent, 0, 100);
        if (order.ProgressPercent >= 100 && order.Status == "InProgress")
        {
            order.Status = "Completed";
            if (order.ProductionLineId is int lid)
            {
                var line = await db.ProductionLines.FirstOrDefaultAsync(l => l.Id == lid, ct);
                if (line?.CurrentWorkOrderId == order.Id)
                    line.CurrentWorkOrderId = null;
            }
        }

        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> RescheduleOrderAsync(int orderId, DateTime newEnd, CancellationToken ct = default)
    {
        var order = await db.WorkOrders.FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order == null) return false;
        order.EstimatedEndDate = newEnd;
        await db.SaveChangesAsync(ct);
        return true;
    }
}
