using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ErpDemo.Web.Models;

/// <summary>Malzeme kartı; satın alınan, üretilen veya satılan stok kalemini tanımlar.</summary>
public class Material
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Malzeme kodu zorunludur.")]
    [StringLength(30, ErrorMessage = "Kod en fazla 30 karakter olabilir.")]
    [Display(Name = "Kod")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Malzeme adı zorunludur.")]
    [StringLength(150, ErrorMessage = "Ad en fazla 150 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Name { get; set; } = string.Empty;

    [EnumDataType(typeof(MaterialType), ErrorMessage = "Geçerli bir malzeme türü seçiniz.")]
    [Display(Name = "Tür")]
    public MaterialType Type { get; set; }

    [EnumDataType(typeof(UnitOfMeasure), ErrorMessage = "Geçerli bir birim seçiniz.")]
    [Display(Name = "Birim")]
    public UnitOfMeasure Unit { get; set; }

    [Range(typeof(decimal), "0", "999999999999999.999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Stok miktarı 0 ile 999.999.999.999.999,999 arasında olmalıdır.")]
    [Display(Name = "Stok")]
    public decimal StockQuantity { get; set; }

    [Range(typeof(decimal), "0", "999999999999999.999", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Kritik seviye 0 ile 999.999.999.999.999,999 arasında olmalıdır.")]
    [Display(Name = "Kritik Seviye")]
    public decimal CriticalStockLevel { get; set; }

    // Eşik değerine eşit stok da ikmal gerektiren kritik stok kabul edilir.
    [NotMapped]
    public bool IsBelowCritical => StockQuantity <= CriticalStockLevel;
}

