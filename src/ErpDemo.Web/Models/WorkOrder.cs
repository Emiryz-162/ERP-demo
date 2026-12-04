using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ErpDemo.Web.Models;

public enum WorkOrderStatus
{
    [Display(Name = "Planlandı")] Planned,
    [Display(Name = "Üretimde")] InProgress,
    [Display(Name = "Tamamlandı")] Completed,
    [Display(Name = "İptal")] Cancelled
}

// İş emri, siparişe bağlı veya stoka üretilecek miktarı izler.
public class WorkOrder
{
    public int Id { get; set; }
    [Required, StringLength(30), Display(Name = "İş emri no")]
    public string WorkOrderNumber { get; set; } = string.Empty;
    public int? SalesOrderId { get; set; }
    public SalesOrder? SalesOrder { get; set; }
    [Display(Name = "Ürün")]
    public int ProductId { get; set; }
    public Material Product { get; set; } = null!;
    [Display(Name = "Planlanan miktar")]
    public decimal Quantity { get; set; }
    [Display(Name = "Üretilen miktar")]
    public decimal ProducedQuantity { get; set; }
    public WorkOrderStatus Status { get; set; } = WorkOrderStatus.Planned;
    [DataType(DataType.Date), Display(Name = "Planlanan başlangıç")]
    public DateTime PlannedStartDate { get; set; } = DateTime.Today;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? CompletedAt { get; set; }
    [NotMapped]
    public decimal RemainingQuantity => Quantity - ProducedQuantity;
}
