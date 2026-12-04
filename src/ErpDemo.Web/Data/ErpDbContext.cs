using ErpDemo.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Data;

public class ErpDbContext(DbContextOptions<ErpDbContext> options) : DbContext(options)
{
    public DbSet<Material> Materials => Set<Material>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var material = modelBuilder.Entity<Material>();
        material.HasIndex(m => m.Code).IsUnique();
        material.Property(m => m.Type).HasConversion<string>().HasMaxLength(30);
        material.Property(m => m.Unit).HasConversion<string>().HasMaxLength(30);
        // Kesirli miktarlar üç ondalık basamakla saklanır.
        material.Property(m => m.StockQuantity).HasPrecision(18, 3);
        material.Property(m => m.CriticalStockLevel).HasPrecision(18, 3);
    }
}

