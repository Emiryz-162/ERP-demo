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
        OverdueOrderCount = await db.SalesOrders.CountAsync(o => o.Status != SalesOrderStatus.Shipped && o.DueDate < DateTime.Today),
        PlannedWorkOrderCount = await db.WorkOrders.CountAsync(w => w.Status == WorkOrderStatus.Planned),
        InProgressWorkOrderCount = await db.WorkOrders.CountAsync(w => w.Status == WorkOrderStatus.InProgress),
        TodayMovementCount = await db.StockMovements.CountAsync(m => m.MovementDate >= DateTime.Today && m.MovementDate < DateTime.Today.AddDays(1))
    });

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
    });
}

