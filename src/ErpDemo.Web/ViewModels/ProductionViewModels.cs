using System.ComponentModel.DataAnnotations;
using ErpDemo.Web.Models;
using ErpDemo.Web.Services;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ErpDemo.Web.ViewModels;

public class WorkOrderCreateViewModel
{
    [Display(Name = "Ürün")]
    public int ProductId { get; set; }
    [Display(Name = "Planlanan miktar")]
    [Range(typeof(decimal), "0.001", "999999999999999.999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Pozitif bir miktar giriniz.")]
    public decimal Quantity { get; set; } = 1;
    [Display(Name = "Planlanan başlangıç"), DataType(DataType.Date)]
    public DateTime PlannedStartDate { get; set; } = DateTime.Today;
    public List<SelectListItem> Products { get; set; } = [];
}

public class WorkOrderIndexViewModel
{
    public WorkOrderStatus? Status { get; set; }
    public List<WorkOrder> WorkOrders { get; set; } = [];
}

public class WorkOrderDetailsViewModel
{
    public WorkOrder WorkOrder { get; set; } = null!;
    public List<MaterialRequirementLine> Requirements { get; set; } = [];
    public string RequirementMessage { get; set; } = string.Empty;
    public bool CanProduce => WorkOrder.Status is WorkOrderStatus.Planned or WorkOrderStatus.InProgress
        && WorkOrder.RemainingQuantity > 0 && Requirements.Count > 0 && Requirements.All(l => l.IsSufficient);
}

public class StockMovementIndexViewModel
{
    public int? MaterialId { get; set; }
    public MovementType? MovementType { get; set; }
    public StockSourceType? SourceType { get; set; }
    [DataType(DataType.Date)]
    public DateTime? DateFrom { get; set; }
    [DataType(DataType.Date)]
    public DateTime? DateTo { get; set; }
    public List<SelectListItem> Materials { get; set; } = [];
    public List<StockMovement> Movements { get; set; } = [];
}

public class StockAdjustmentViewModel
{
    [Display(Name = "Malzeme")]
    public int MaterialId { get; set; }
    [Display(Name = "Hareket"), EnumDataType(typeof(MovementType))]
    public MovementType MovementType { get; set; }
    [Display(Name = "Miktar")]
    [Range(typeof(decimal), "0.001", "999999999999999.999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Pozitif bir miktar giriniz.")]
    public decimal Quantity { get; set; }
    [Required(ErrorMessage = "Stok düzeltme nedeni zorunludur."), StringLength(500), Display(Name = "Sayım farkı / neden")]
    public string Reason { get; set; } = string.Empty;
    public List<SelectListItem> Materials { get; set; } = [];
}
