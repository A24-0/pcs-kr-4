using Microsoft.EntityFrameworkCore;
using ProductionSystem.Models;

namespace ProductionSystem.Data;

public static class ProductionDbSeeder
{
    public static async Task SeedAsync(ProductionDbContext db, CancellationToken ct = default)
    {
        if (await db.Products.AnyAsync(ct)) return;

        var steel = new Material { Name = "Сталь листовая", Quantity = 1200, UnitOfMeasure = "кг", MinimalStock = 200 };
        var paint = new Material { Name = "Краска порошковая", Quantity = 40, UnitOfMeasure = "кг", MinimalStock = 15 };
        var bolts = new Material { Name = "Болты М8", Quantity = 5000, UnitOfMeasure = "шт", MinimalStock = 1000 };
        db.Materials.AddRange(steel, paint, bolts);

        var lineA = new ProductionLine { Name = "Линия A — сборка", Status = "Active", EfficiencyFactor = 1.1f };
        var lineB = new ProductionLine { Name = "Линия B — покраска", Status = "Stopped", EfficiencyFactor = 0.9f };
        db.ProductionLines.AddRange(lineA, lineB);

        await db.SaveChangesAsync(ct);

        var cabinet = new Product
        {
            Name = "Шкаф металлический",
            Description = "Архивный шкаф",
            Category = "Мебель",
            Specifications = """{"height_mm":1800,"depth_mm":450}""",
            MinimalStock = 5,
            ProductionTimePerUnit = 45
        };
        var bracket = new Product
        {
            Name = "Кронштейн усиленный",
            Description = "Для полок",
            Category = "Крепёж",
            Specifications = """{"load_kg":40}""",
            MinimalStock = 20,
            ProductionTimePerUnit = 12
        };
        db.Products.AddRange(cabinet, bracket);
        await db.SaveChangesAsync(ct);

        db.ProductMaterials.AddRange(
            new ProductMaterial { ProductId = cabinet.Id, MaterialId = steel.Id, QuantityNeeded = 8 },
            new ProductMaterial { ProductId = cabinet.Id, MaterialId = paint.Id, QuantityNeeded = 0.4m },
            new ProductMaterial { ProductId = cabinet.Id, MaterialId = bolts.Id, QuantityNeeded = 24 },
            new ProductMaterial { ProductId = bracket.Id, MaterialId = steel.Id, QuantityNeeded = 0.5m },
            new ProductMaterial { ProductId = bracket.Id, MaterialId = bolts.Id, QuantityNeeded = 4 }
        );

        var wo = new WorkOrder
        {
            ProductId = cabinet.Id,
            ProductionLineId = lineA.Id,
            Quantity = 10,
            StartDate = DateTime.UtcNow.Date,
            EstimatedEndDate = DateTime.UtcNow.Date.AddDays(1),
            Status = "Pending",
            ProgressPercent = 0
        };
        db.WorkOrders.Add(wo);
        await db.SaveChangesAsync(ct);
    }
}
