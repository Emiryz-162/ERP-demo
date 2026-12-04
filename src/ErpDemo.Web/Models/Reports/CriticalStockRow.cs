namespace ErpDemo.Web.Models.Reports;

public class CriticalStockRow
{
    public int MaterialId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public MaterialType Type { get; set; }
    public UnitOfMeasure Unit { get; set; }
    public decimal StockQuantity { get; set; }
    public decimal CriticalStockLevel { get; set; }
    public decimal Shortage { get; set; }
    public decimal OpenRequirement { get; set; }
}
