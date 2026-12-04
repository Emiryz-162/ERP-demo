using System.ComponentModel.DataAnnotations;

namespace ErpDemo.Web.Models;

// Ürün ağacı, bir birim mamulün bileşenlerini tanımlar.
public class BillOfMaterial
{
    public int Id { get; set; }
    [Display(Name = "Mamul")]
    public int ProductId { get; set; }
    public Material Product { get; set; } = null!;
    [StringLength(200, ErrorMessage = "Açıklama en fazla 200 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public ICollection<BomLine> Lines { get; set; } = new List<BomLine>();
}
