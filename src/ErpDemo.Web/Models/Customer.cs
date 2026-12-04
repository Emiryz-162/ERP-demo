using System.ComponentModel.DataAnnotations;

namespace ErpDemo.Web.Models;

public class Customer
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Müşteri kodu zorunludur.")]
    [StringLength(20, ErrorMessage = "Kod en fazla 20 karakter olabilir.")]
    [Display(Name = "Kod")]
    public string Code { get; set; } = string.Empty;
    [Required(ErrorMessage = "Firma adı zorunludur.")]
    [StringLength(150, ErrorMessage = "Firma adı en fazla 150 karakter olabilir.")]
    [Display(Name = "Firma adı")]
    public string Name { get; set; } = string.Empty;
    [StringLength(100, ErrorMessage = "Şehir en fazla 100 karakter olabilir.")]
    [Display(Name = "Şehir")]
    public string? City { get; set; }
}
