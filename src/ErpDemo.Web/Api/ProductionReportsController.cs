using System.ComponentModel.DataAnnotations;
using ErpDemo.Web.Data;
using ErpDemo.Web.Models;
using ErpDemo.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ErpDemo.Web.Api;

[ApiController]
[Route("api/uretim-bildirimi")]
public class ProductionReportsController(ErpDbContext db, ProductionService production) : ControllerBase
{
    /// <summary>MES üretimini kaydeder; bileşen sarfı ve mamul girişi birlikte yapılır.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ProductionReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Post(ProductionReportRequest request)
    {
        var validation = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), validation, true);
        foreach (var error in validation)
            ModelState.AddModelError(error.MemberNames.FirstOrDefault() ?? "", error.ErrorMessage!);
        if (!ModelState.IsValid) return BadRequest(new ValidationProblemDetails(ModelState)
        {
            Status = StatusCodes.Status400BadRequest, Title = "İstek alanlarını kontrol ediniz."
        });
        var work = await db.WorkOrders.SingleOrDefaultAsync(w => w.WorkOrderNumber == request.IsEmriNo);
        if (work is null) return NotFound(new ProblemDetails { Status = 404, Title = "İş emri bulunamadı." });
        var result = await production.ReportProductionAsync(work.Id, request.Miktar, StockSourceType.MesReport,
            request.BildirimZamani, "MES bildirimi" + (string.IsNullOrWhiteSpace(request.Istasyon) ? "" : " — İstasyon: " + request.Istasyon));
        if (!result.Success)
        {
            var status = result.ErrorCode == OperationErrorCode.NotFound ? 404 : 409;
            var problem = new ProblemDetails { Status = status, Title = result.Message };
            problem.Extensions["shortages"] = result.Errors;
            return StatusCode(status, problem);
        }
        return Ok(CreateResponse(work, result.Message));
    }

    /// <summary>MES için iş emrinin güncel üretim durumunu getirir.</summary>
    [HttpGet("/api/is-emirleri/{isEmriNo}")]
    [ProducesResponseType(typeof(ProductionReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(string isEmriNo)
    {
        var work = await db.WorkOrders.AsNoTracking().SingleOrDefaultAsync(w => w.WorkOrderNumber == isEmriNo);
        return work is null ? NotFound(new ProblemDetails { Status = 404, Title = "İş emri bulunamadı." }) : Ok(CreateResponse(work, "İş emri durumu."));
    }

    private static ProductionReportResponse CreateResponse(WorkOrder work, string message) =>
        new(true, message, work.WorkOrderNumber, work.ProducedQuantity, work.RemainingQuantity, work.Status.GetDisplayName());
}
