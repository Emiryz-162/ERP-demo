using System.ComponentModel.DataAnnotations;
using ErpDemo.Web.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ErpDemo.Web.ViewModels;

public class BomCreateViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Mamul seçiniz.")]
    [Display(Name = "Mamul")]
    public int ProductId { get; set; }
    [StringLength(200, ErrorMessage = "Açıklama en fazla 200 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }
    [ValidateNever]
    public List<SelectListItem> Products { get; set; } = [];
}

public class BomLineInputViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Bileşen seçiniz.")]
    [Display(Name = "Bileşen")]
    public int ComponentId { get; set; }
    [Range(typeof(decimal), "0.001", "999999999999999.999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Miktar 0,001 ile 999.999.999.999.999,999 arasında olmalıdır.")]
    [Display(Name = "Miktar")]
    public decimal Quantity { get; set; } = 1;
}

public class BomDetailsViewModel
{
    public BillOfMaterial Bom { get; set; } = null!;
    public BomLineInputViewModel Input { get; set; } = new();
    public List<SelectListItem> Components { get; set; } = [];
}
