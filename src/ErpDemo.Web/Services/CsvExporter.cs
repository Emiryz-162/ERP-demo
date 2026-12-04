using System.Globalization;
using System.Text;
using ErpDemo.Web.Models;

namespace ErpDemo.Web.Services;

public class CsvExporter
{
    public byte[] Export<T>(IEnumerable<string> headers, IEnumerable<T> rows, Func<T, object?[]> selector)
    {
        var culture = CultureInfo.GetCultureInfo("tr-TR");
        string Escape(object? value)
        {
            var text = value is decimal quantity ? quantity.ToQuantity()
                : value is IFormattable f ? f.ToString(null, culture) : value?.ToString() ?? "";
            return text.IndexOfAny([';', '"', '\r', '\n']) >= 0 ? "\"" + text.Replace("\"", "\"\"") + "\"" : text;
        }
        var csv = new StringBuilder();
        csv.AppendJoin(';', headers.Select(Escape)).Append("\r\n");
        foreach (var row in rows) csv.AppendJoin(';', selector(row).Select(Escape)).Append("\r\n");
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
    }
}
