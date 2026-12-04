using ErpDemo.Web.Models;
using ErpDemo.Web.Models.Reports;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Data;

public class ErpDbContext(DbContextOptions<ErpDbContext> options) : DbContext(options)
{
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<BillOfMaterial> BillOfMaterials => Set<BillOfMaterial>();
    public DbSet<BomLine> BomLines => Set<BomLine>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<CriticalStockRow> CriticalStockRows => Set<CriticalStockRow>();
    public DbSet<OverdueOrderRow> OverdueOrderRows => Set<OverdueOrderRow>();
    public DbSet<MonthlyProductionRow> MonthlyProductionRows => Set<MonthlyProductionRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var critical = modelBuilder.Entity<CriticalStockRow>();
        critical.HasNoKey().ToView("vw_CriticalStock", "dbo");
        critical.Property(x => x.Type).HasConversion<string>();
        critical.Property(x => x.Unit).HasConversion<string>();
        critical.Property(x => x.StockQuantity).HasPrecision(18, 3);
        critical.Property(x => x.CriticalStockLevel).HasPrecision(18, 3);
        critical.Property(x => x.Shortage).HasPrecision(19, 3);
        critical.Property(x => x.OpenRequirement).HasPrecision(38, 6);
        var overdue = modelBuilder.Entity<OverdueOrderRow>();
        overdue.HasNoKey().ToView("vw_OverdueSalesOrders", "dbo");
        overdue.Property(x => x.Status).HasConversion<string>();
        overdue.Property(x => x.Quantity).HasPrecision(18, 3);
        var monthly = modelBuilder.Entity<MonthlyProductionRow>();
        monthly.HasNoKey().ToView((string?)null);
        monthly.Property(x => x.Unit).HasConversion<string>();
        monthly.Property(x => x.ProducedQuantity).HasPrecision(38, 3);

        var material = modelBuilder.Entity<Material>();
        material.HasIndex(m => m.Code).IsUnique();
        material.Property(m => m.Type).HasConversion<string>().HasMaxLength(30);
        material.Property(m => m.Unit).HasConversion<string>().HasMaxLength(30);
        // Kesirli miktarlar üç ondalık basamakla saklanır.
        material.Property(m => m.StockQuantity).HasPrecision(18, 3).IsConcurrencyToken();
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

        var work = modelBuilder.Entity<WorkOrder>();
        work.HasIndex(w => w.WorkOrderNumber).IsUnique();
        work.HasOne(w => w.Product).WithMany().HasForeignKey(w => w.ProductId).OnDelete(DeleteBehavior.Restrict);
        work.HasOne(w => w.SalesOrder).WithMany(o => o.WorkOrders).HasForeignKey(w => w.SalesOrderId).OnDelete(DeleteBehavior.Restrict);
        work.Property(w => w.Quantity).HasPrecision(18, 3);
        work.Property(w => w.ProducedQuantity).HasPrecision(18, 3).IsConcurrencyToken();
        work.Property(w => w.Status).HasConversion<string>().HasMaxLength(30).IsConcurrencyToken();
        work.Property(w => w.PlannedStartDate).HasColumnType("date");
        work.ToTable(t =>
        {
            t.HasCheckConstraint("CK_WorkOrders_Quantity", "[Quantity] > 0 AND [ProducedQuantity] >= 0 AND [ProducedQuantity] <= [Quantity]");
        });

        var movement = modelBuilder.Entity<StockMovement>();
        movement.HasOne(m => m.Material).WithMany().HasForeignKey(m => m.MaterialId).OnDelete(DeleteBehavior.Restrict);
        movement.HasIndex(m => new { m.MaterialId, m.MovementDate });
        movement.Property(m => m.Quantity).HasPrecision(18, 3);
        movement.Property(m => m.BalanceAfter).HasPrecision(18, 3);
        movement.Property(m => m.MovementType).HasConversion<string>().HasMaxLength(30);
        movement.Property(m => m.SourceType).HasConversion<string>().HasMaxLength(30);
        movement.ToTable(t => t.HasCheckConstraint("CK_StockMovements_Quantity", "[Quantity] > 0 AND [BalanceAfter] >= 0"));
    }
}

