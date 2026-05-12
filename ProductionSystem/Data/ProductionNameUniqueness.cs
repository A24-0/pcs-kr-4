using Microsoft.EntityFrameworkCore;

namespace ProductionSystem.Data;

public static class ProductionNameUniqueness
{
    public static Task<bool> IsMaterialNameTakenAsync(ProductionDbContext db, string name, int? excludeId, CancellationToken ct)
    {
        var n = name.Trim();
        if (n.Length == 0) return Task.FromResult(false);
        var lower = n.ToLowerInvariant();
        var q = db.Materials.AsNoTracking().Where(m => m.Name.ToLower() == lower);
        if (excludeId.HasValue) q = q.Where(m => m.Id != excludeId.Value);
        return q.AnyAsync(ct);
    }

    public static Task<bool> IsProductNameTakenAsync(ProductionDbContext db, string name, int? excludeId, CancellationToken ct)
    {
        var n = name.Trim();
        if (n.Length == 0) return Task.FromResult(false);
        var lower = n.ToLowerInvariant();
        var q = db.Products.AsNoTracking().Where(p => p.Name.ToLower() == lower);
        if (excludeId.HasValue) q = q.Where(p => p.Id != excludeId.Value);
        return q.AnyAsync(ct);
    }

    public static Task<bool> IsProductionLineNameTakenAsync(ProductionDbContext db, string name, int? excludeId, CancellationToken ct)
    {
        var n = name.Trim();
        if (n.Length == 0) return Task.FromResult(false);
        var lower = n.ToLowerInvariant();
        var q = db.ProductionLines.AsNoTracking().Where(l => l.Name.ToLower() == lower);
        if (excludeId.HasValue) q = q.Where(l => l.Id != excludeId.Value);
        return q.AnyAsync(ct);
    }
}
