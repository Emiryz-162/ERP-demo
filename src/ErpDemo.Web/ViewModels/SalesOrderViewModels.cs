using System.ComponentModel.DataAnnotations;
using ErpDemo.Web.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ErpDemo.Web.ViewModels;

public class SalesOrderFormViewModel : IValidatableObject
{
    public int Id { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Müşteri seçiniz.")]
    [Display(Name = "Müşteri")]
    public int CustomerId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Mamul seçiniz.")]
    [Display(Name = "Mamul")]
    public int ProductId { get; set; }
    [Range(typeof(decimal), "0.001", "999999999999999.999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Miktar 0,001 ile 999.999.999.999.999,999 arasında olmalıdır.")]
    [Display(Name = "Miktar")]
    public decimal Quantity { get; set; } = 1;
    [DataType(DataType.Date), Display(Name = "Sipariş tarihi")]
    public DateTime OrderDate { get; set; } = DateTime.Today;
    [DataType(DataType.Date), Display(Name = "Termin tarihi")]
    public DateTime DueDate { get; set; } = DateTime.Today;
    [StringLength(1000, ErrorMessage = "Notlar en fazla 1000 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }
    [ValidateNever]
    public List<SelectListItem> Customers { get; set; } = [];
    [ValidateNever]
    public List<SelectListItem> Products { get; set; } = [];
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DueDate.Date < OrderDate.Date)
            yield return new ValidationResult("Termin tarihi sipariş tarihinden önce olamaz.", [nameof(DueDate)]);
    }
}

public class SalesOrderIndexViewModel
{
    public SalesOrderStatus? Status { get; set; }
    public int? CustomerId { get; set; }
    public List<SelectListItem> Customers { get; set; } = [];
    public IReadOnlyList<SalesOrder> Orders { get; set; } = [];
}
