namespace ErpDemo.Web.Models.Reports;

public class MonthlyProductionRow
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string ProductCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public UnitOfMeasure Unit { get; set; }
    public decimal ProducedQuantity { get; set; }
    public int WorkOrderCount { get; set; }
}
