using ErpDemo.Web.Models;
using ErpDemo.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ErpDemo.Web.Controllers;

public class ReportsController(ReportService reports, CsvExporter csv) : Controller
{
    public IActionResult Index() => View();

    public async Task<IActionResult> CriticalStock(string? format)
    {
        var rows = await reports.CriticalStockAsync();
        return IsCsv(format) ? Download(csv.Export(["Kod", "Ad", "Tür", "Birim", "Stok", "Kritik seviye", "Eksik", "Açık ihtiyaç"], rows,
            x => [x.Code, x.Name, x.Type.GetDisplayName(), x.Unit.GetDisplayName(), x.StockQuantity, x.CriticalStockLevel, x.Shortage, x.OpenRequirement]), "kritik-stok") : View(rows);
    }

    public async Task<IActionResult> OverdueOrders(string? format)
    {
        var rows = await reports.OverdueOrdersAsync();
        return IsCsv(format) ? Download(csv.Export(["Sipariş no", "Müşteri", "Ürün kodu", "Ürün adı", "Miktar", "Sipariş tarihi", "Termin tarihi", "Gecikme (gün)", "Durum"], rows,
            x => [x.OrderNumber, x.CustomerName, x.ProductCode, x.ProductName, x.Quantity, x.OrderDate.ToString("dd.MM.yyyy"), x.DueDate.ToString("dd.MM.yyyy"), x.DaysOverdue, x.Status.GetDisplayName()]), "geciken-siparisler") : View(rows);
    }

    public async Task<IActionResult> MonthlyProduction(int? year, string? format)
    {
        var selected = year ?? DateTime.Today.Year;
        if (selected < 1 || selected > 9998)
        {
            TempData["Error"] = "Yıl 1 ile 9998 arasında olmalıdır.";
            return RedirectToAction(nameof(MonthlyProduction));
        }
        ViewData["Year"] = selected;
        var rows = await reports.MonthlyProductionAsync(selected);
        return IsCsv(format) ? Download(csv.Export(["Yıl", "Ay", "Ürün kodu", "Ürün adı", "Birim", "Üretilen miktar", "İş emri sayısı"], rows,
            x => [x.Year, x.Month, x.ProductCode, x.ProductName, x.Unit.GetDisplayName(), x.ProducedQuantity, x.WorkOrderCount]), $"aylik-uretim-{selected}") : View(rows);
    }

    private static bool IsCsv(string? format) => string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase);
    private FileContentResult Download(byte[] content, string name) => File(content, "text/csv; charset=utf-8", $"{name}-{DateTime.Today:yyyy-MM-dd}.csv");
}
