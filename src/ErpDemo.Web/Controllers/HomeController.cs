using System.Diagnostics;
using ErpDemo.Web.Data;
using ErpDemo.Web.Models;
using ErpDemo.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Controllers;

public class HomeController(ErpDbContext db) : Controller
{
    public async Task<IActionResult> Index() => View(new DashboardViewModel
    {
        MaterialCount = await db.Materials.CountAsync(),
        CriticalMaterialCount = await db.Materials.CountAsync(
            m => m.StockQuantity <= m.CriticalStockLevel),
        OpenOrderCount = await db.SalesOrders.CountAsync(o => o.Status == SalesOrderStatus.Open),
        OverdueOrderCount = await db.SalesOrders.CountAsync(o => o.Status != SalesOrderStatus.Shipped && o.DueDate < DateTime.Today)
    });

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
    });
}

