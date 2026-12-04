using ErpDemo.Web.Data;
using ErpDemo.Web.Models.Reports;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Services;

public class ReportService(ErpDbContext db)
{
    public Task<List<CriticalStockRow>> CriticalStockAsync() => db.CriticalStockRows.OrderBy(x => x.Code).ToListAsync();
    public Task<List<OverdueOrderRow>> OverdueOrdersAsync() => db.OverdueOrderRows.OrderByDescending(x => x.DaysOverdue).ThenBy(x => x.OrderNumber).ToListAsync();
    // Saklı yordam sonuçlarına SQL tarafında LINQ koşulu eklenemez.
    public Task<List<MonthlyProductionRow>> MonthlyProductionAsync(int year) => db.MonthlyProductionRows
        .FromSqlInterpolated($"EXEC dbo.sp_MonthlyProductionSummary @Year={year}").ToListAsync();
}
