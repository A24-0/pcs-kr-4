using Microsoft.EntityFrameworkCore;
using ProductionSystem.Models;

namespace ProductionSystem.Data;

public class ProductionDbContext(DbContextOptions<ProductionDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductionLine> ProductionLines => Set<ProductionLine>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<ProductMaterial> ProductMaterials => Set<ProductMaterial>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Material>(e =>
        {
            e.HasIndex(m => m.Name).IsUnique();
        });
        modelBuilder.Entity<Product>(e =>
        {
            e.HasIndex(p => p.Name).IsUnique();
        });
        modelBuilder.Entity<ProductMaterial>(e =>
        {
            e.HasKey(x => new { x.ProductId, x.MaterialId });
            e.HasOne(x => x.Product).WithMany(p => p.ProductMaterials).HasForeignKey(x => x.ProductId);
            e.HasOne(x => x.Material).WithMany(m => m.ProductMaterials).HasForeignKey(x => x.MaterialId);
        });

        modelBuilder.Entity<WorkOrder>(e =>
        {
            e.HasOne(w => w.Product).WithMany(p => p.WorkOrders).HasForeignKey(w => w.ProductId);
            e.HasOne(w => w.ProductionLine).WithMany(l => l.WorkOrders).HasForeignKey(w => w.ProductionLineId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ProductionLine>(e =>
        {
            e.HasIndex(l => l.Name).IsUnique();
            e.Property(l => l.EfficiencyFactor).HasDefaultValue(1f);
        });
    }
}
