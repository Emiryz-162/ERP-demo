using System.Globalization;

namespace ErpDemo.Web.Models;

public static class QuantityFormat
{
    /// <summary>Miktarları gereksiz ondalık sıfırlar olmadan, en fazla üç ondalık basamakla gösterir.</summary>
    public static string ToQuantity(this decimal value) => value.ToString("#,##0.###", CultureInfo.CurrentCulture);
}
