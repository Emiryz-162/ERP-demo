using System.Data;
using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using ErpDemo.Web.Data;
using ErpDemo.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;

namespace ErpDemo.Web.Services;

public class OrderImportService(ErpDbContext db, OrderNumberGenerator numbers)
{
    private static readonly string[] Headers = ["MusteriKodu", "UrunKodu", "Miktar", "TerminTarihi", "Not"];
    private record Row(int Number, string Raw, string[] Values);

    public async Task<ImportResult> ImportAsync(Stream stream, string fileName)
    {
        var rows = new List<Row>();
        try
        {
            switch (Path.GetExtension(fileName).ToLowerInvariant())
            {
                case ".csv":
                    using (var reader = new StreamReader(stream, new UTF8Encoding(false, true), true, leaveOpen: true))
                    {
                        var source = await reader.ReadToEndAsync();
                        var sourceLines = source.Split('\n');
                        using var parser = new TextFieldParser(new StringReader(source));
                        parser.SetDelimiters(";");
                        parser.HasFieldsEnclosedInQuotes = true;
                        if (!(parser.ReadFields() ?? []).SequenceEqual(Headers))
                            return FileError("CSV başlıkları MusteriKodu;UrunKodu;Miktar;TerminTarihi;Not olmalıdır.");
                        while (!parser.EndOfData)
                        {
                            var line = (int)parser.LineNumber;
                            try
                            {
                                var values = parser.ReadFields() ?? [];
                                // Hatalı EDI satırının tırnak ve boşlukları inceleme için korunur.
                                var nextLine = parser.LineNumber < 0 ? sourceLines.Length + 1 : (int)parser.LineNumber;
                                var raw = string.Join('\n', sourceLines.Skip(line - 1).Take(nextLine - line)).TrimEnd('\r', '\n');
                                rows.Add(new Row(line, raw, values));
                            }
                            catch (MalformedLineException)
                            {
                                rows.Add(new Row(line, parser.ErrorLine ?? "", []));
                            }
                        }
                    }
                    break;
                case ".xml":
                    using (var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = 1048576 }))
                    {
                        var document = XDocument.Load(reader);
                        if (document.Root?.Name != "Siparisler" || document.Root.Elements().Any(x => x.Name != "Siparis"))
                            return FileError("XML kökü Siparisler, kayıtları Siparis olmalıdır.");
                        var index = 0;
                        foreach (var element in document.Root.Elements("Siparis"))
                            rows.Add(new Row(++index, element.ToString(SaveOptions.DisableFormatting), Headers.Select(h => (string?)element.Element(h) ?? "").ToArray()));
                    }
                    break;
                default: return FileError("Yalnızca .csv veya .xml dosyaları desteklenir.");
            }
        }
        catch (MalformedLineException)
        {
            return FileError("CSV başlık satırı okunamadı. Ayraçları ve tırnakları kontrol ediniz.");
        }
        catch (Exception ex) when (ex is XmlException or DecoderFallbackException or IOException)
        {
            return FileError("Dosya okunamadı. UTF-8 kodlamasını ve XML yapısını kontrol ediniz.");
        }

        var result = new ImportResult { Success = true, TotalRows = rows.Count, Message = "İçe aktarma tamamlandı." };
        var today = DateTime.Today;
        var customers = await db.Customers.AsNoTracking().ToDictionaryAsync(x => x.Code, StringComparer.OrdinalIgnoreCase);
        var products = await db.Materials.AsNoTracking().ToDictionaryAsync(x => x.Code, StringComparer.OrdinalIgnoreCase);
        var orders = new List<SalesOrder>();
        foreach (var row in rows)
        {
            var errors = new List<string>();
            if (row.Values.Length != 5)
            {
                result.RowErrors.Add(new ImportRowError { RowNumber = row.Number, RawData = row.Raw, Errors = ["Satır beş alan içermeli ve tırnaklar doğru kapatılmalıdır."] });
                continue;
            }
            var values = row.Values.Select(x => x.Trim()).ToArray();
            if (!customers.TryGetValue(values[0], out var customer)) errors.Add("Müşteri kodu bulunamadı.");
            if (!products.TryGetValue(values[1], out var product)) errors.Add("Ürün kodu bulunamadı.");
            else if (product.Type != MaterialType.FinishedGood) errors.Add("Ürün mamul türünde olmalıdır.");
            if (!decimal.TryParse(values[2].Replace(',', '.'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out var quantity) || !QuantityRules.IsValid(quantity))
                errors.Add("Miktar pozitif, stok sınırları içinde ve en fazla üç ondalık basamaklı olmalıdır.");
            if (!DateTime.TryParseExact(values[3], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var due))
                errors.Add("Termin tarihi yyyy-MM-dd biçiminde olmalıdır.");
            else if (due < today) errors.Add("Termin tarihi bugünden önce olamaz.");
            var notes = "EDI: " + Path.GetFileName(fileName) + (values[4].Length > 0 ? " — " + values[4] : "");
            if (notes.Length > 1000) errors.Add("Dosya adı ve not toplamı 1000 karakteri aşamaz.");
            if (errors.Count > 0)
                result.RowErrors.Add(new ImportRowError { RowNumber = row.Number, RawData = row.Raw, Errors = errors });
            else orders.Add(new SalesOrder { CustomerId = customer!.Id, ProductId = product!.Id, Quantity = quantity,
                OrderDate = today, DueDate = due, Status = SalesOrderStatus.Open, Notes = notes });
        }
        if (orders.Count == 0) return result;
        // EDI belgeleri tek seferde kaydedilir; numara aralığı aynı işlemde ayrılır.
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable) : null;
        var firstNumber = await numbers.GenerateAsync(today.Year);
        var prefix = firstNumber[..(firstNumber.LastIndexOf('-') + 1)];
        var sequence = int.Parse(firstNumber[prefix.Length..], CultureInfo.InvariantCulture);
        foreach (var order in orders) order.OrderNumber = prefix + (sequence++).ToString("D4", CultureInfo.InvariantCulture);
        db.SalesOrders.AddRange(orders);
        try
        {
            await db.SaveChangesAsync();
            if (transaction is not null) await transaction.CommitAsync();
            result.CreatedOrderNumbers.AddRange(orders.Select(x => x.OrderNumber));
            result.CreatedOrders.AddRange(orders.Select(x => new ImportedOrder(x.Id, x.OrderNumber)));
            return result;
        }
        catch (DbUpdateException)
        {
            if (transaction is not null) await transaction.RollbackAsync();
            foreach (var order in orders) db.Entry(order).State = EntityState.Detached;
            return FileError("Siparişler kaydedilemedi. Veriler değişmiş olabilir; tekrar deneyiniz.", rows.Count);
        }
    }

    private static ImportResult FileError(string message, int total = 0)
    {
        var result = new ImportResult { Message = message, TotalRows = total };
        result.RowErrors.Add(new ImportRowError { RowNumber = 0, Errors = [message] });
        return result;
    }
}
