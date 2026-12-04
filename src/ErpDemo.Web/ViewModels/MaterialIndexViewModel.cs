using ErpDemo.Web.Models;

namespace ErpDemo.Web.ViewModels;

public class MaterialIndexViewModel
{
    public string? Search { get; set; }
    public MaterialType? Type { get; set; }
    public IReadOnlyList<Material> Materials { get; set; } = [];
}

