using System.Globalization;
using System.Text;
using ErpDemo.Web.Models;
using ErpDemo.Web.Services;

namespace ErpDemo.Tests;

public class QuantityFormatTests
{
    [Fact]
    public void QuantitiesUseSignificantDecimalsAndTurkishGrouping()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            (decimal Value, string Expected)[] examples =
            [
                (3.000m, "3"), (24.000m, "24"), (2364.000m, "2.364"),
                (2.500m, "2,5"), (0.150m, "0,15"), (0.125m, "0,125"), (0.000m, "0")
            ];
            foreach (var (value, expected) in examples)
                Assert.Equal(expected, value.ToQuantity());
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [Fact]
    public void CsvQuantitiesUseSignificantDecimalsAndTurkishGrouping()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            var bytes = new CsvExporter().Export(["Miktar"],
                new[] { 3.000m, 24.000m, 2364.000m, 2.500m, 0.150m, 0.125m, 0.000m }, x => [x]);
            Assert.Equal("Miktar\r\n3\r\n24\r\n2.364\r\n2,5\r\n0,15\r\n0,125\r\n0\r\n",
                Encoding.UTF8.GetString(bytes[3..]));
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }
}
