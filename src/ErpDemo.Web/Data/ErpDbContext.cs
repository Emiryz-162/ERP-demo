using ErpDemo.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Data;

public class ErpDbContext(DbContextOptions<ErpDbContext> options) : DbContext(options)
{
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<BillOfMaterial> BillOfMaterials => Set<BillOfMaterial>();
    public DbSet<BomLine> BomLines => Set<BomLine>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var material = modelBuilder.Entity<Material>();
        material.HasIndex(m => m.Code).IsUnique();
        material.Property(m => m.Type).HasConversion<string>().HasMaxLength(30);
        material.Property(m => m.Unit).HasConversion<string>().HasMaxLength(30);
        // Kesirli miktarlar üç ondalık basamakla saklanır.
        material.Property(m => m.StockQuantity).HasPrecision(18, 3);
        material.Property(m => m.CriticalStockLevel).HasPrecision(18, 3);

        var bom = modelBuilder.Entity<BillOfMaterial>();
        bom.HasIndex(b => b.ProductId).IsUnique();
        bom.HasOne(b => b.Product).WithMany().HasForeignKey(b => b.ProductId).OnDelete(DeleteBehavior.Restrict);
        var line = modelBuilder.Entity<BomLine>();
        line.HasIndex(l => new { l.BillOfMaterialId, l.ComponentId }).IsUnique();
        line.HasOne(l => l.BillOfMaterial).WithMany(b => b.Lines).HasForeignKey(l => l.BillOfMaterialId).OnDelete(DeleteBehavior.Cascade);
        line.HasOne(l => l.Component).WithMany().HasForeignKey(l => l.ComponentId).OnDelete(DeleteBehavior.Restrict);
        // Eşzamanlı miktar eklemelerinde önceki değer kontrol edilerek kayıp güncelleme önlenir.
        line.Property(l => l.Quantity).HasPrecision(18, 3).IsConcurrencyToken();
        line.ToTable(t => t.HasCheckConstraint("CK_BomLines_Quantity", "[Quantity] > 0"));

        modelBuilder.Entity<Customer>().HasIndex(c => c.Code).IsUnique();
        var order = modelBuilder.Entity<SalesOrder>();
        order.HasIndex(o => o.OrderNumber).IsUnique();
        order.HasOne(o => o.Customer).WithMany().HasForeignKey(o => o.CustomerId).OnDelete(DeleteBehavior.Restrict);
        order.HasOne(o => o.Product).WithMany().HasForeignKey(o => o.ProductId).OnDelete(DeleteBehavior.Restrict);
        order.Property(o => o.Quantity).HasPrecision(18, 3);
        order.Property(o => o.Status).HasConversion<string>().HasMaxLength(30).IsConcurrencyToken();
        order.Property(o => o.OrderDate).HasColumnType("date");
        order.Property(o => o.DueDate).HasColumnType("date");
        order.ToTable(t =>
        {
            t.HasCheckConstraint("CK_SalesOrders_Quantity", "[Quantity] > 0");
            t.HasCheckConstraint("CK_SalesOrders_Dates", "[DueDate] >= [OrderDate]");
        });
    }
}

