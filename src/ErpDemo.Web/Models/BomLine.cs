using System.ComponentModel.DataAnnotations;

namespace ErpDemo.Web.Models;

public class BomLine
{
    public int Id { get; set; }
    public int BillOfMaterialId { get; set; }
    public BillOfMaterial BillOfMaterial { get; set; } = null!;
    public int ComponentId { get; set; }
    public Material Component { get; set; } = null!;
    [Range(typeof(decimal), "0.001", "999999999999999.999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Miktar 0,001 ile 999.999.999.999.999,999 arasında olmalıdır.")]
    [Display(Name = "Miktar")]
    public decimal Quantity { get; set; }
}
