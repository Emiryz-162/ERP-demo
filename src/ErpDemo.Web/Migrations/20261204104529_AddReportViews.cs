using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpDemo.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddReportViews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Açık iş emirleri kalan üretim miktarı üzerinden bileşen ihtiyacı oluşturur.
            migrationBuilder.Sql("""
                CREATE VIEW dbo.vw_CriticalStock AS
                SELECT m.Id AS MaterialId, m.Code, m.Name, m.Type, m.Unit,
                    m.StockQuantity, m.CriticalStockLevel,
                    m.CriticalStockLevel - m.StockQuantity AS Shortage,
                    COALESCE(r.OpenRequirement, 0) AS OpenRequirement
                FROM dbo.Materials AS m
                LEFT JOIN (
                    SELECT l.ComponentId,
                        SUM(l.Quantity * (w.Quantity - w.ProducedQuantity)) AS OpenRequirement
                    FROM dbo.WorkOrders AS w
                    INNER JOIN dbo.BillOfMaterials AS b ON b.ProductId = w.ProductId
                    INNER JOIN dbo.BomLines AS l ON l.BillOfMaterialId = b.Id
                    WHERE w.Status IN ('Planned', 'InProgress')
                    GROUP BY l.ComponentId
                ) AS r ON r.ComponentId = m.Id
                WHERE m.StockQuantity <= m.CriticalStockLevel;
                """);
            migrationBuilder.Sql("""
                CREATE VIEW dbo.vw_OverdueSalesOrders AS
                SELECT o.OrderNumber, c.Name AS CustomerName, p.Code AS ProductCode,
                    p.Name AS ProductName, o.Quantity, o.OrderDate, o.DueDate,
                    DATEDIFF(day, o.DueDate, CAST(GETDATE() AS date)) AS DaysOverdue, o.Status
                FROM dbo.SalesOrders AS o
                INNER JOIN dbo.Customers AS c ON c.Id = o.CustomerId
                INNER JOIN dbo.Materials AS p ON p.Id = o.ProductId
                WHERE o.Status <> 'Shipped' AND o.DueDate < CAST(GETDATE() AS date);
                """);
            migrationBuilder.Sql("""
                CREATE PROCEDURE dbo.sp_MonthlyProductionSummary @Year int
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SELECT YEAR(s.MovementDate) AS [Year], MONTH(s.MovementDate) AS [Month],
                        p.Code AS ProductCode, p.Name AS ProductName, p.Unit,
                        SUM(s.Quantity) AS ProducedQuantity,
                        COUNT(DISTINCT s.SourceDocumentNo) AS WorkOrderCount
                    FROM dbo.StockMovements AS s
                    INNER JOIN dbo.Materials AS p ON p.Id = s.MaterialId
                    WHERE s.MovementType = 'In'
                        AND s.SourceType IN ('WorkOrderOutput', 'MesReport')
                        AND YEAR(s.MovementDate) = @Year
                    GROUP BY YEAR(s.MovementDate), MONTH(s.MovementDate), p.Code, p.Name, p.Unit
                    ORDER BY [Month], ProductCode;
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE dbo.sp_MonthlyProductionSummary;");
            migrationBuilder.Sql("DROP VIEW dbo.vw_OverdueSalesOrders;");
            migrationBuilder.Sql("DROP VIEW dbo.vw_CriticalStock;");
        }
    }
}
