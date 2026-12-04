using System.ComponentModel.DataAnnotations;

namespace ErpDemo.Web.Models;

public enum MovementType
{
    [Display(Name = "Giriş")] In,
    [Display(Name = "Çıkış")] Out
}

public enum StockSourceType
{
    [Display(Name = "Açılış stoğu")] Opening,
    [Display(Name = "İş emri sarfı")] WorkOrderConsumption,
    [Display(Name = "İş emri üretim girişi")] WorkOrderOutput,
    [Display(Name = "Sevkiyat")] Shipment,
    [Display(Name = "Stok düzeltme")] Adjustment,
    [Display(Name = "MES bildirimi")] MesReport
}

// Stok defteri, her giriş/çıkış sonrasındaki bakiyeyi belge numarasıyla saklar.
public class StockMovement
{
    public int Id { get; set; }
    public int MaterialId { get; set; }
    public Material Material { get; set; } = null!;
    public MovementType MovementType { get; set; }
    public decimal Quantity { get; set; }
    public DateTime MovementDate { get; set; } = DateTime.Now;
    public StockSourceType SourceType { get; set; }
    [Required, StringLength(30)]
    public string SourceDocumentNo { get; set; } = string.Empty;
    [StringLength(500)]
    public string? Description { get; set; }
    public decimal BalanceAfter { get; set; }
}
