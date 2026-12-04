using System.ComponentModel.DataAnnotations;

namespace ErpDemo.Web.Api;

/// <summary>MES istasyonunun üretim gerçekleşmesi.</summary>
public class ProductionReportRequest
{
    /// <summary>ERP iş emri numarası.</summary>
    [Required(ErrorMessage = "İş emri numarası zorunludur."), StringLength(30)]
    public string IsEmriNo { get; set; } = "";
    /// <summary>Pozitif üretim miktarı (en fazla üç ondalık).</summary>
    [Range(typeof(decimal), "0.001", "999999999999999.999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Pozitif bir miktar giriniz.")]
    public decimal Miktar { get; set; }
    /// <summary>Üretimin yapıldığı istasyon.</summary>
    [StringLength(200)]
    public string? Istasyon { get; set; }
    /// <summary>Boş ise sunucu zamanı kullanılır.</summary>
    public DateTime? BildirimZamani { get; set; }
}

public record ProductionReportResponse(bool Basarili, string Mesaj, string IsEmriNo,
    decimal UretilenToplam, decimal Kalan, string Durum);
