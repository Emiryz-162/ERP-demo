namespace ErpDemo.Web.Services;

public enum OperationErrorCode { None, NotFound, BusinessRule }

public class OperationResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public List<string> Errors { get; init; } = [];
    public int? Id { get; init; }
    public OperationErrorCode ErrorCode { get; init; }
    public static OperationResult Ok(string message, int? id = null) => new() { Success = true, Message = message, Id = id };
    public static OperationResult Fail(string message, IEnumerable<string>? errors = null,
        OperationErrorCode errorCode = OperationErrorCode.BusinessRule) =>
        new() { Message = message, Errors = errors?.ToList() ?? [], ErrorCode = errorCode };
}

internal static class QuantityRules
{
    public const decimal Maximum = 999999999999999.999m;
    public static bool IsValid(decimal quantity) => quantity > 0 && quantity <= Maximum && decimal.Round(quantity, 3) == quantity;
}
