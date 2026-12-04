using System.ComponentModel.DataAnnotations;

namespace ErpDemo.Web.Models;

public enum UnitOfMeasure
{
    [Display(Name = "Adet")] Piece,
    [Display(Name = "Kg")] Kilogram,
    [Display(Name = "Metre")] Meter,
    [Display(Name = "m²")] SquareMeter,
    [Display(Name = "Litre")] Liter
}

