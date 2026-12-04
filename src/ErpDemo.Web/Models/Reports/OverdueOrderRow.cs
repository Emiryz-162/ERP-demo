namespace ErpDemo.Web.Models.Reports;

public class OverdueOrderRow
{
    public string OrderNumber { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string ProductCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public decimal Quantity { get; set; }
    public DateTime OrderDate { get; set; }
    public DateTime DueDate { get; set; }
    public int DaysOverdue { get; set; }
    public SalesOrderStatus Status { get; set; }
}
