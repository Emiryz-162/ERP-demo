using System.Text;
using ErpDemo.Web.Api;
using ErpDemo.Web.Models;
using ErpDemo.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ErpDemo.Web.Data;
using ErpDemo.Web.Models.Reports;

namespace ErpDemo.Tests;

public class IntegrationTests
{
    [Fact]
    public void ReportTypesAreKeylessAndHaveNoTables()
    {
        using var db = new ErpDbContext(new DbContextOptionsBuilder<ErpDbContext>().UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=ErpDemo").Options);
        foreach (var type in new[] { typeof(CriticalStockRow), typeof(OverdueOrderRow), typeof(MonthlyProductionRow) })
        {
            var entity = db.Model.FindEntityType(type)!;
            Assert.Null(entity.FindPrimaryKey());
            Assert.Null(entity.GetTableName());
        }
        Assert.Equal("vw_CriticalStock", db.Model.FindEntityType(typeof(CriticalStockRow))!.GetViewName());
        Assert.Equal("vw_OverdueSalesOrders", db.Model.FindEntityType(typeof(OverdueOrderRow))!.GetViewName());
    }

    [Theory]
    [InlineData("bad.txt", "anything")]
    [InlineData("bad.csv", "wrong;headers")]
    [InlineData("bad.csv", "\"unterminated")]
    [InlineData("bad.xml", "<Other/> ")]
    public async Task InvalidFileFormatImportsNothing(string name, string input)
    {
        await using var db = TestDatabase.Create();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(input));
        var result = await new OrderImportService(db, new OrderNumberGenerator(db)).ImportAsync(stream, name);
        Assert.False(result.Success);
        Assert.Equal(0, Assert.Single(result.RowErrors).RowNumber);
        Assert.Empty(db.SalesOrders);
    }

    [Fact]
    public async Task RejectedCsvPreservesOriginalQuotedRecord()
    {
        await using var db = TestDatabase.Create();
        const string raw = " YOK ;MM-001;-1;bozuk;\"not; \"\"alıntı\"\"\"";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("MusteriKodu;UrunKodu;Miktar;TerminTarihi;Not\n" + raw));
        var result = await new OrderImportService(db, new OrderNumberGenerator(db)).ImportAsync(stream, "test.csv");
        Assert.Equal(raw, Assert.Single(result.RowErrors).RawData);
    }

    [Fact]
    public async Task ImportRejectsPastDatesAndExcessPrecision()
    {
        await using var db = TestDatabase.Create();
        db.Customers.Add(new Customer { Code = "M", Name = "Müşteri" });
        db.Materials.Add(new Material { Code = "P", Name = "Ürün", Type = MaterialType.FinishedGood });
        await db.SaveChangesAsync();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes($"MusteriKodu;UrunKodu;Miktar;TerminTarihi;Not\nM;P;0.0001;{DateTime.Today.AddDays(-1):yyyy-MM-dd};"));
        var result = await new OrderImportService(db, new OrderNumberGenerator(db)).ImportAsync(stream, "bad.csv");
        var error = Assert.Single(result.RowErrors);
        Assert.Equal(2, error.Errors.Count);
        Assert.Contains(error.Errors, x => x.Contains("bugünden önce"));
        Assert.Empty(db.SalesOrders);
    }

    [Fact]
    public async Task ApiRejectsInvalidRequestAndReportsMissingStatus()
    {
        await using var db = TestDatabase.Create();
        var controller = new ProductionReportsController(db, new ProductionService(db, new MaterialRequirementService(db), new InventoryService(db)));
        Assert.IsType<NotFoundObjectResult>(await controller.Get("UNKNOWN"));
        var invalid = Assert.IsType<BadRequestObjectResult>(await controller.Post(new ProductionReportRequest()));
        Assert.Equal(400, invalid.StatusCode);
        Assert.NotEmpty(Assert.IsType<ValidationProblemDetails>(invalid.Value).Errors);
        Assert.Empty(db.StockMovements);
    }

    [Fact]
    public void CsvHasBomAndEscapesTurkishExcelValues()
    {
        var bytes = new CsvExporter().Export(["Ad", "Miktar"], new[] { "a;\"b" }, x => [x, 2.5m]);
        Assert.Equal(new byte[] { 239, 187, 191 }, bytes.Take(3));
        Assert.Equal("Ad;Miktar\r\n\"a;\"\"b\";2,5\r\n", Encoding.UTF8.GetString(bytes[3..]));
    }

    [Theory]
    [InlineData("csv")]
    [InlineData("xml")]
    public async Task ImportValidRowsAndReportAllErrors(string extension)
    {
        await using var db = TestDatabase.Create();
        db.Customers.Add(new Customer { Code = "M-001", Name = "Müşteri" });
        db.Materials.AddRange(new Material { Code = "MM-001", Name = "Mamul", Type = MaterialType.FinishedGood },
            new Material { Code = "HM-001", Name = "Ham" });
        await db.SaveChangesAsync();
        var date = DateTime.Today.AddYears(1).ToString("yyyy-MM-dd");
        var input = extension == "csv"
            ? $"MusteriKodu;UrunKodu;Miktar;TerminTarihi;Not\nM-001;MM-001;2,5;{date};\"Test; not\"\nM-001;MM-001;2.5;{date};Not\nYOK;HM-001;-1;bozuk;Not"
            : $"<Siparisler><Siparis><MusteriKodu>M-001</MusteriKodu><UrunKodu>MM-001</UrunKodu><Miktar>2,5</Miktar><TerminTarihi>{date}</TerminTarihi></Siparis><Siparis><MusteriKodu>M-001</MusteriKodu><UrunKodu>MM-001</UrunKodu><Miktar>2.5</Miktar><TerminTarihi>{date}</TerminTarihi></Siparis><Siparis><MusteriKodu>YOK</MusteriKodu><UrunKodu>HM-001</UrunKodu><Miktar>-1</Miktar><TerminTarihi>bozuk</TerminTarihi></Siparis></Siparisler>";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(input));
        var result = await new OrderImportService(db, new OrderNumberGenerator(db)).ImportAsync(stream, "test." + extension);
        Assert.Equal(3, result.TotalRows);
        Assert.Equal(2, result.ImportedCount);
        Assert.Equal(2, result.CreatedOrderNumbers.Distinct().Count());
        var error = Assert.Single(result.RowErrors);
        Assert.Equal(extension == "csv" ? 4 : 3, error.RowNumber);
        Assert.Equal(4, error.Errors.Count);
        Assert.Contains(error.Errors, x => x.Contains("Müşteri"));
        Assert.Contains(error.Errors, x => x.Contains("mamul"));
        Assert.Contains(error.Errors, x => x.Contains("Miktar"));
        Assert.Contains(error.Errors, x => x.Contains("tarih"));
        Assert.Contains("YOK", error.RawData);
        Assert.All(db.SalesOrders, x => { Assert.Equal(2.5m, x.Quantity); Assert.StartsWith("EDI: test.", x.Notes); });
        if (extension == "csv") Assert.Contains(db.SalesOrders, x => x.Notes!.Contains("Test; not"));
    }

    [Fact]
    public async Task MalformedXmlImportsNothing()
    {
        await using var db = TestDatabase.Create();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("<Siparisler><Siparis></Siparis>"));
        var result = await new OrderImportService(db, new OrderNumberGenerator(db)).ImportAsync(stream, "bad.xml");
        Assert.False(result.Success);
        Assert.Equal(0, Assert.Single(result.RowErrors).RowNumber);
        Assert.Empty(db.SalesOrders);
    }

    [Theory]
    [InlineData("UNKNOWN", 10, 404)]
    [InlineData("WO-1", 1, 409)]
    [InlineData("WO-1", 10, 200)]
    public async Task MesReturnsStatusAndUpdatesStockOnlyOnSuccess(string number, int stock, int status)
    {
        await using var db = TestDatabase.Create();
        var raw = new Material { Code = "RAW", Name = "Ham", StockQuantity = stock };
        var product = new Material { Code = "MM", Name = "Mamul", Type = MaterialType.FinishedGood };
        db.BillOfMaterials.Add(new BillOfMaterial { Product = product, Lines = [new BomLine { Component = raw, Quantity = 2 }] });
        db.WorkOrders.Add(new WorkOrder { WorkOrderNumber = "WO-1", Product = product, Quantity = 3 });
        await db.SaveChangesAsync();
        var controller = new ProductionReportsController(db, new ProductionService(db, new MaterialRequirementService(db), new InventoryService(db)));
        var action = await controller.Post(new ProductionReportRequest { IsEmriNo = number, Miktar = 3, Istasyon = "Hat 1" });
        Assert.Equal(status, Assert.IsAssignableFrom<ObjectResult>(action).StatusCode);
        if (status == 200)
        {
            var response = Assert.IsType<ProductionReportResponse>(Assert.IsType<OkObjectResult>(action).Value);
            Assert.True(response.Basarili);
            Assert.Equal(3, response.UretilenToplam);
            Assert.Equal(0, response.Kalan);
            Assert.Equal(4, raw.StockQuantity);
            Assert.Equal(3, product.StockQuantity);
            Assert.Contains(db.StockMovements, x => x.SourceType == StockSourceType.MesReport && x.Description!.Contains("Hat 1"));
        }
        else
        {
            Assert.Equal(stock, raw.StockQuantity);
            Assert.Empty(db.StockMovements);
            if (status == 409)
            {
                var problem = Assert.IsType<ProblemDetails>(Assert.IsType<ObjectResult>(action).Value);
                Assert.NotEmpty(Assert.IsType<List<string>>(problem.Extensions["shortages"]));
            }
        }
    }
}
