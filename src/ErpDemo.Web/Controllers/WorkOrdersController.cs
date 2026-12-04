using ErpDemo.Web.Data;
using ErpDemo.Web.Models;
using ErpDemo.Web.Services;
using ErpDemo.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Controllers;

public class WorkOrdersController(ErpDbContext db, WorkOrderService workOrders,
    MaterialRequirementService requirements, ProductionService production) : Controller
{
    public async Task<IActionResult> Index(WorkOrderStatus? status)
    {
        var query = db.WorkOrders.AsNoTracking().Include(w => w.Product).Include(w => w.SalesOrder).AsQueryable();
        if (status.HasValue) query = query.Where(w => w.Status == status);
        return View(new WorkOrderIndexViewModel { Status = status,
            WorkOrders = await query.OrderByDescending(w => w.Id).ToListAsync() });
    }

    public async Task<IActionResult> Create() => View(await Populate(new()));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(WorkOrderCreateViewModel model)
    {
        if (!ModelState.IsValid) return View(await Populate(model));
        var result = await workOrders.CreateManualAsync(model.ProductId, model.Quantity, model.PlannedStartDate);
        if (!result.Success) { ModelState.AddModelError(string.Empty, result.Message); return View(await Populate(model)); }
        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = result.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var work = await db.WorkOrders.AsNoTracking().Include(w => w.Product).Include(w => w.SalesOrder).SingleOrDefaultAsync(w => w.Id == id);
        if (work is null) return NotFound();
        var calculation = await requirements.CalculateResultAsync(work.ProductId, work.RemainingQuantity);
        return View(new WorkOrderDetailsViewModel { WorkOrder = work,
            Requirements = calculation.Lines, RequirementMessage = calculation.Message });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id) => ShowResult(await production.CompleteAsync(id), id);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id) => ShowResult(await workOrders.CancelAsync(id), id);

    private IActionResult ShowResult(OperationResult result, int id)
    {
        TempData[result.Success ? "Success" : "Error"] = string.Join(" ", new[] { result.Message }.Concat(result.Errors));
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<WorkOrderCreateViewModel> Populate(WorkOrderCreateViewModel model)
    {
        model.Products = await db.Materials.Where(m => m.Type == MaterialType.FinishedGood || m.Type == MaterialType.SemiFinished)
            .OrderBy(m => m.Code).Select(m => new SelectListItem(m.Code + " — " + m.Name, m.Id.ToString())).ToListAsync();
        return model;
    }
}
