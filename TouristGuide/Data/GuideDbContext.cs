using Microsoft.EntityFrameworkCore;
using TouristGuide.Models;

namespace TouristGuide.Data;

public class GuideDbContext(DbContextOptions<GuideDbContext> options) : DbContext(options)
{
    public DbSet<City> Cities => Set<City>();
    public DbSet<Attraction> Attractions => Set<Attraction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<City>(e =>
        {
            e.HasIndex(x => new { x.Name, x.Region }).IsUnique();
        });

        modelBuilder.Entity<Attraction>(e =>
        {
            e.HasOne(a => a.City)
                .WithMany(c => c.Attractions)
                .HasForeignKey(a => a.CityId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(a => new { a.CityId, a.Name }).IsUnique();
        });
    }
}
