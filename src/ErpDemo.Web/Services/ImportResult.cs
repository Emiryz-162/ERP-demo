namespace ErpDemo.Web.Services;

public class ImportResult : OperationResult
{
    public int TotalRows { get; set; }
    public int ImportedCount => CreatedOrderNumbers.Count;
    public List<string> CreatedOrderNumbers { get; } = [];
    public List<ImportedOrder> CreatedOrders { get; } = [];
    public List<ImportRowError> RowErrors { get; } = [];
}

public record ImportedOrder(int Id, string OrderNumber);

public class ImportRowError
{
    public int RowNumber { get; init; }
    public string RawData { get; init; } = "";
    public List<string> Errors { get; init; } = [];
}
