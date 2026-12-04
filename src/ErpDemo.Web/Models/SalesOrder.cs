using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ErpDemo.Web.Models;

// Demo siparişi tek mamul içerir; gerçek ERP sistemlerinde sipariş satırları bulunur.
public class SalesOrder : IValidatableObject
{
    public int Id { get; set; }
    [Required, StringLength(30)]
    [Display(Name = "Sipariş no")]
    public string OrderNumber { get; set; } = string.Empty;
    [Display(Name = "Müşteri")]
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    [Display(Name = "Mamul")]
    public int ProductId { get; set; }
    public Material Product { get; set; } = null!;
    [Range(typeof(decimal), "0.001", "999999999999999.999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Miktar 0,001 ile 999.999.999.999.999,999 arasında olmalıdır.")]
    [Display(Name = "Miktar")]
    public decimal Quantity { get; set; }
    [DataType(DataType.Date), Display(Name = "Sipariş tarihi")]
    public DateTime OrderDate { get; set; } = DateTime.Today;
    [DataType(DataType.Date), Display(Name = "Termin tarihi")]
    public DateTime DueDate { get; set; } = DateTime.Today;
    public SalesOrderStatus Status { get; set; } = SalesOrderStatus.Open;
    [StringLength(1000, ErrorMessage = "Notlar en fazla 1000 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();
    [NotMapped]
    public bool IsOverdue => Status != SalesOrderStatus.Shipped && DueDate.Date < DateTime.Today;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DueDate.Date < OrderDate.Date)
            yield return new ValidationResult("Termin tarihi sipariş tarihinden önce olamaz.", [nameof(DueDate)]);
    }
}
