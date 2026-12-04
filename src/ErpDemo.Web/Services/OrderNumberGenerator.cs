using System.Globalization;
using ErpDemo.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Services;

public class OrderNumberGenerator(ErpDbContext db)
{
    public async Task<string> GenerateAsync(int year, string documentType = "SO")
    {
        var prefix = $"{documentType}-{year:D4}-";
        var numbers = documentType == "WO"
            ? await db.WorkOrders.Where(o => o.WorkOrderNumber.StartsWith(prefix)).Select(o => o.WorkOrderNumber).ToListAsync()
            : await db.SalesOrders.Where(o => o.OrderNumber.StartsWith(prefix)).Select(o => o.OrderNumber).ToListAsync();
        // Mevcut en büyük numaradan devam edilir; yıl başında sıra yenilenir.
        var sequence = numbers.Select(n => int.TryParse(n[prefix.Length..], NumberStyles.None,
            CultureInfo.InvariantCulture, out var value) ? value : 0).DefaultIfEmpty().Max() + 1;
        return prefix + sequence.ToString("D4", CultureInfo.InvariantCulture);
    }
}
