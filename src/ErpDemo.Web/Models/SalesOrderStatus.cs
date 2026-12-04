using System.ComponentModel.DataAnnotations;

namespace ErpDemo.Web.Models;

public enum SalesOrderStatus
{
    [Display(Name = "Açık")] Open,
    [Display(Name = "Üretimde")] InProduction,
    [Display(Name = "Sevk edildi")] Shipped
}
