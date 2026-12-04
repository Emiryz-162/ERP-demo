# Teknik doküman

## Mimari ve temel tercihler

Uygulama **ASP.NET Core 8 MVC + EF Core 8.0.22 + SQL Server Express LocalDB** kullanır. Razor görünümleri HTML üretir; Bootstrap ve jQuery form arayüzünü destekler. MES için aynı uygulamada REST API ve Swashbuckle 6.9.0 ile Swagger vardır.

Ana işlem akışı **Controllers → Services → ErpDbContext → SQL Server** şeklindedir. Controller HTTP isteğini/formu alır, servisi çağırır ve görünüm/JSON döndürür. Üretim, stok, sevkiyat, ihtiyaç hesabı ve aktarım kuralları servislerdedir; MVC ve API aynı üretim mantığını kullanır. Servisler, HTTP isteğine gerek kalmadan test edilebilir. Bu ayrım mutlak değildir: malzeme/müşteri kartı, BOM ve sipariş formu işlemlerinin bazı doğrulamaları ve EF işlemleri controller içindedir. Ayrı repository katmanı yoktur.

Servisler DI ile `Scoped` kaydedilir ve istek boyunca aynı `ErpDbContext` örneğini paylaşır. `OperationResult` beklenen iş kuralı hatalarını exception yerine sonuç olarak taşır:

| Alan | Anlamı |
|---|---|
| `Success`, `Message` | Başarı durumu ve kullanıcı mesajı |
| `Errors` | Ayrıntılı hata listesi; örneğin eksik bileşenler |
| `Id` | Oluşturulan kaydın isteğe bağlı kimliği |
| `ErrorCode` | `None`, `NotFound`, `BusinessRule`; API'nin hata durumunu seçmesine yardımcı olur |

`MaterialRequirementResult` ihtiyaç satırlarını, `ImportResult` aktarım sayılarını, oluşan siparişleri ve satır hatalarını ekler. API bu nesneyi doğrudan döndürmez; başarı DTO'su veya Problem Details üretir.

### İşlem bütünlüğü ve eşzamanlılık

- `ProductionService.ReportProductionAsync`, açık transaction içinde emri okur; durum, miktar, reçete, stok ve sayısal sınırları denetler. `InventoryService.StageMovementAsync` ile bileşen çıkışlarını ve ürün girişini hazırlar, üretilen miktar/durumu günceller. Tek `SaveChangesAsync` ve `CommitAsync` ile kesinleştirir. Kayıt hatasında rollback ve `ChangeTracker.Clear()` uygulanır; erken dönüşte transaction commit edilmez.
- `CompleteAsync` aynı metoda kalan miktarı gönderir. Kısmi bildirim `InProgress`, kalan sıfırsa `Completed` üretir. MES de aynı servisi çağırır; farklı olan ürün girişinin `MesReport` kaynağıdır.
- `SalesOrderService.ShipAsync` stok çıkışı ve sipariş durumunu transaction içinde birlikte kaydeder.
- Sipariş/iş emri oluşturma ve EDI numara aralığı ayırma işlemlerinde ilişkisel sağlayıcı için `Serializable` kullanılır. Numara üretici mevcut yılın en büyük **sayısal** son ekini bir artırır; yeni yılda sıralama yeniden başlar. Benzersiz indeksler ek güvence sağlar.
- `Material.StockQuantity`, `BomLine.Quantity`, `SalesOrder.Status`, `WorkOrder.ProducedQuantity` ve `WorkOrder.Status` concurrency token'dır. EF güncellemede eski değeri de kontrol eder. Çakışmalar kullanıcıya yenileme mesajı/iş kuralı hatası olarak yansır; otomatik tekrar yoktur.
- Enum değerleri `HasConversion<string>()` ile veritabanında İngilizce enum adı olarak saklanır; Türkçe etiketler `Display`/`GetDisplayName()` ile gösterilir.
- Kalıcı miktarlar `decimal(18,3)` kullanır; kayan nokta yerine kesin ondalık değer tutar. Servis miktarları pozitif, en fazla üç ondalıklı ve `999999999999999.999` sınırında doğrular. Raporlarda SQL aritmetiği/toplamı nedeniyle daha geniş hassasiyetler vardır.

## Proje klasör yapısı

```text
ERP-demo/
├── ERP-demo.sln
├── .config/dotnet-tools.json       # Yerel dotnet-ef 8.0.22
├── src/ErpDemo.Web/
│   ├── Api/                       # MES istek/yanıtı ve API controller
│   ├── Controllers/               # MVC ekranları ve form işlemleri
│   ├── Data/                      # ErpDbContext, SeedData
│   ├── Migrations/                # Şema, view ve saklı yordam
│   ├── Models/                    # İş varlıkları ve enum'lar
│   │   └── Reports/               # Anahtarsız rapor sonuçları
│   ├── Services/                  # Stok, üretim, ihtiyaç, rapor, EDI
│   ├── ViewModels/                # Ekranlara özel veri/form modelleri
│   ├── Views/                     # Razor ekranları ve ortak parçalar
│   ├── wwwroot/                   # CSS, JS, kütüphaneler
│   │   └── samples/               # CSV/XML sipariş örnekleri
│   ├── Properties/launchSettings.json
│   ├── appsettings.json
│   ├── ErpDemo.Web.http            # API çağrı örnekleri
│   └── Program.cs                 # DI, middleware, Migrate + SeedData
├── tests/ErpDemo.Tests/            # xUnit testleri
└── docs/                          # Belgeler ve ekran görüntüleri
```

## Veri modeli

Aşağıdaki türler SQL Server türleridir. `?` açıklaması alanın NULL olabileceğini belirtir; diğer sütunlar zorunludur. Yedi iş tablosunun `Id` alanı `int IDENTITY(1,1)` birincil anahtardır. Navigasyon koleksiyonları ayrı sütun değildir.

### Material → Materials

| Sütun | Tür | Açıklama |
|---|---|---|
| Id | int | Birincil anahtar |
| Code | nvarchar(30) | Benzersiz malzeme kodu |
| Name | nvarchar(150) | Malzeme adı |
| Type | nvarchar(30) | `RawMaterial`, `SemiFinished`, `FinishedGood` |
| Unit | nvarchar(30) | `Piece`, `Kilogram`, `Meter`, `SquareMeter`, `Liter` |
| StockQuantity | decimal(18,3) | Güncel stok; concurrency token |
| CriticalStockLevel | decimal(18,3) | Kritik stok eşiği |

`IsBelowCritical` hesaplanan C# özelliğidir (`StockQuantity <= CriticalStockLevel`), `[NotMapped]` olduğu için sütun değildir. Negatif stok uygulama servislerinde engellenir; `Materials` tablosunda ayrıca stok CHECK kısıtı yoktur.

### BillOfMaterial → BillOfMaterials

| Sütun | Tür | Açıklama |
|---|---|---|
| Id | int | Birincil anahtar |
| ProductId | int | Materials FK; benzersiz, ürün başına tek ağaç |
| Description | nvarchar(200), NULL | Açıklama |
| CreatedAt | datetime2 | Oluşturulma zamanı; C# varsayılanı `DateTime.Now` |

### BomLine → BomLines

| Sütun | Tür | Açıklama |
|---|---|---|
| Id | int | Birincil anahtar |
| BillOfMaterialId | int | BillOfMaterials FK |
| ComponentId | int | Bileşen Materials FK |
| Quantity | decimal(18,3) | Bir birim ürünün bileşen miktarı; concurrency token |

`(BillOfMaterialId, ComponentId)` benzersizdir. `CK_BomLines_Quantity`: `[Quantity] > 0`. BOM silinirse satırlar Cascade ile silinir.

### Customer → Customers

| Sütun | Tür | Açıklama |
|---|---|---|
| Id | int | Birincil anahtar |
| Code | nvarchar(20) | Benzersiz müşteri kodu |
| Name | nvarchar(150) | Firma adı |
| City | nvarchar(100), NULL | Şehir |

### SalesOrder → SalesOrders

| Sütun | Tür | Açıklama |
|---|---|---|
| Id | int | Birincil anahtar |
| OrderNumber | nvarchar(30) | Benzersiz `SO-yıl-sıra` numarası |
| CustomerId | int | Customers FK |
| ProductId | int | Materials FK; uygulama mamul olmasını denetler |
| Quantity | decimal(18,3) | Tek ürünün sipariş miktarı |
| OrderDate | date | Sipariş tarihi |
| DueDate | date | Termin tarihi |
| Status | nvarchar(30) | `Open`, `InProduction`, `Shipped`; concurrency token |
| Notes | nvarchar(1000), NULL | Sipariş/EDI notu |
| CreatedAt | datetime2 | Oluşturulma zamanı |

`CK_SalesOrders_Quantity`: `[Quantity] > 0`; `CK_SalesOrders_Dates`: `[DueDate] >= [OrderDate]`. `IsOverdue` hesaplanan ve eşlenmeyen özelliktir; sevk edilmemiş ve termini geçmiş kaydı belirtir.

### WorkOrder → WorkOrders

| Sütun | Tür | Açıklama |
|---|---|---|
| Id | int | Birincil anahtar |
| WorkOrderNumber | nvarchar(30) | Benzersiz `WO-yıl-sıra` numarası |
| SalesOrderId | int, NULL | SalesOrders FK; NULL ise stoka üretim |
| ProductId | int | Materials FK; mamul veya yarı mamul |
| Quantity | decimal(18,3) | Planlanan üretim |
| ProducedQuantity | decimal(18,3) | Toplam gerçekleşen; concurrency token |
| Status | nvarchar(30) | `Planned`, `InProgress`, `Completed`, `Cancelled`; concurrency token |
| PlannedStartDate | date | Planlanan başlangıç |
| CreatedAt | datetime2 | Oluşturulma zamanı |
| CompletedAt | datetime2, NULL | Tamamlanma zamanı |

`CK_WorkOrders_Quantity`: `[Quantity] > 0 AND [ProducedQuantity] >= 0 AND [ProducedQuantity] <= [Quantity]`. `RemainingQuantity = Quantity - ProducedQuantity` hesaplanır, saklanmaz.

### StockMovement → StockMovements

| Sütun | Tür | Açıklama |
|---|---|---|
| Id | int | Birincil anahtar |
| MaterialId | int | Materials FK |
| MovementType | nvarchar(30) | `In` veya `Out` |
| Quantity | decimal(18,3) | Pozitif hareket miktarı; yön ayrı alandadır |
| MovementDate | datetime2 | Hareket zamanı |
| SourceType | nvarchar(30) | `Opening`, `WorkOrderConsumption`, `WorkOrderOutput`, `Shipment`, `Adjustment`, `MesReport` |
| SourceDocumentNo | nvarchar(30) | `OPENING`, `ADJ`, iş emri veya sipariş numarası |
| Description | nvarchar(500), NULL | Gerekçe veya MES istasyonu gibi açıklama |
| BalanceAfter | decimal(18,3) | Hareket sonrası stok bakiyesi |

`(MaterialId, MovementDate)` indeksi vardır. `CK_StockMovements_Quantity`: `[Quantity] > 0 AND [BalanceAfter] >= 0`. `SourceDocumentNo` metin referansıdır; sipariş/iş emrine FK değildir.

Tüm malzeme FK'ları, müşteri–sipariş ve sipariş–iş emri ilişkileri `Restrict` kullanır. BOM başlığı–satır ilişkisi `Cascade` istisnasıdır. Tarih/saat başlangıç değerleri modelde atanır; migration'da SQL `DEFAULT GETDATE()` tanımlı değildir.

### İlişkiler

```mermaid
erDiagram
    Material ||--o| BillOfMaterial : "ürünün ağacı"
    BillOfMaterial ||--o{ BomLine : "bileşen satırları"
    Material ||--o{ BomLine : "bileşen"
    Customer ||--o{ SalesOrder : "sipariş verir"
    Material ||--o{ SalesOrder : "satılan mamul"
    SalesOrder o|--o{ WorkOrder : "üretime dönüşür"
    Material ||--o{ WorkOrder : "üretilen ürün"
    Material ||--o{ StockMovement : "stok hareketleri"
    Material {
        int Id PK
        string Code UK
        string Name
        string Type
        string Unit
        decimal StockQuantity
        decimal CriticalStockLevel
    }
    BillOfMaterial {
        int Id PK
        int ProductId FK,UK
        string Description
        datetime CreatedAt
    }
    BomLine {
        int Id PK
        int BillOfMaterialId FK
        int ComponentId FK
        decimal Quantity
    }
    Customer {
        int Id PK
        string Code UK
        string Name
        string City
    }
    SalesOrder {
        int Id PK
        string OrderNumber UK
        int CustomerId FK
        int ProductId FK
        decimal Quantity
        datetime OrderDate
        datetime DueDate
        string Status
        string Notes
        datetime CreatedAt
    }
    WorkOrder {
        int Id PK
        string WorkOrderNumber UK
        int SalesOrderId FK
        int ProductId FK
        decimal Quantity
        decimal ProducedQuantity
        string Status
        datetime PlannedStartDate
        datetime CreatedAt
        datetime CompletedAt
    }
    StockMovement {
        int Id PK
        int MaterialId FK
        string MovementType
        decimal Quantity
        datetime MovementDate
        string SourceType
        string SourceDocumentNo
        string Description
        decimal BalanceAfter
    }
```

ER diyagramında türler sadeleştirilmiştir; NULL ve SQL hassasiyetleri yukarıdaki tablolardadır. Bir sipariş birden çok iş emri kaydına bağlanabilir; örneğin iptal sonrası yeniden açılan emirler geçmişte kalır. Bir iş emri en fazla bir siparişe bağlıdır.

## Veritabanı rapor nesneleri

Kaynak: [AddReportViews migration](../src/ErpDemo.Web/Migrations/20261204104529_AddReportViews.cs). İki view ve bir saklı yordam oluşturulur; `Down` bunları ters sırada kaldırır.

### dbo.vw_CriticalStock

Yalnızca `StockQuantity <= CriticalStockLevel` kartlarını getirir. `Shortage` kritik seviyeye farktır; net üretim açığı değildir. `OpenRequirement`, `Planned`/`InProgress` emirlerin kalan miktarları × doğrudan reçete miktarlarının bileşen bazında toplamıdır. Kritik olmayan malzeme, açık ihtiyacı olsa da bu view'a girmez.

```sql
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
```

### dbo.vw_OverdueSalesOrders

Sevk edilmemiş ve termini SQL Server'ın bugünkü tarihinden önce olan siparişleri müşteri/ürün bilgileriyle getirir. `DATEDIFF` gecikme gününü hesaplar; bugünkü termin dahil değildir.

```sql
CREATE VIEW dbo.vw_OverdueSalesOrders AS
SELECT o.OrderNumber, c.Name AS CustomerName, p.Code AS ProductCode,
    p.Name AS ProductName, o.Quantity, o.OrderDate, o.DueDate,
    DATEDIFF(day, o.DueDate, CAST(GETDATE() AS date)) AS DaysOverdue, o.Status
FROM dbo.SalesOrders AS o
INNER JOIN dbo.Customers AS c ON c.Id = o.CustomerId
INNER JOIN dbo.Materials AS p ON p.Id = o.ProductId
WHERE o.Status <> 'Shipped' AND o.DueDate < CAST(GETDATE() AS date);
```

### dbo.sp_MonthlyProductionSummary

`@Year` parametresinde, yalnızca `In` yönlü ve `WorkOrderOutput`/`MesReport` kaynaklı hareketleri toplar. Açılış ve stok düzeltmeleri üretim sayılmaz. Ay/ürün bazında miktar toplamı ve farklı iş emri belge sayısı döner. İş emrinin tamamlanmış olması şart değildir; kısmi girişler de sayılır. Yarı mamul üretimleri de rapordadır.

```sql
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
```

Bu SQL blokları migration'daki nesne tanımlarıyla aynıdır. Normal kurulumda elle çalıştırılmaz; migration uygular. Elle çalıştırılacaksa her `CREATE` ayrı batch olmalıdır.

### EF eşlemeleri ve rapor sonuçları

`ErpDbContext.OnModelCreating` üç sonucu da `HasNoKey()` ile tanımlar; ayrı tablo veya yazılabilir iş varlığı değildir.

**CriticalStockRow:** `ToView("vw_CriticalStock", "dbo")`.

| Sonuç sütunu | Tür | Açıklama |
|---|---|---|
| MaterialId | int | Malzeme kimliği; rapor modelinde PK değildir |
| Code | string | Malzeme kodu |
| Name | string | Malzeme adı |
| Type | MaterialType | SQL string değerinden enum |
| Unit | UnitOfMeasure | SQL string değerinden enum |
| StockQuantity | decimal(18,3) | Mevcut stok |
| CriticalStockLevel | decimal(18,3) | Kritik eşik |
| Shortage | decimal(19,3) | Kritik eşik − stok |
| OpenRequirement | decimal(38,6) | Açık emirlerin doğrudan bileşen ihtiyacı |

**OverdueOrderRow:** `ToView("vw_OverdueSalesOrders", "dbo")`.

| Sonuç sütunu | Tür | Açıklama |
|---|---|---|
| OrderNumber | string | Sipariş numarası |
| CustomerName | string | Müşteri firma adı |
| ProductCode | string | Mamul kodu |
| ProductName | string | Mamul adı |
| Quantity | decimal(18,3) | Sipariş miktarı |
| OrderDate | DateTime | SQL date: sipariş tarihi |
| DueDate | DateTime | SQL date: termin |
| DaysOverdue | int | Gecikme gün sayısı |
| Status | SalesOrderStatus | SQL string değerinden enum |

**MonthlyProductionRow:** `ToView((string?)null)`; fiziksel bir view'a bağlı değildir.

| Sonuç sütunu | Tür | Açıklama |
|---|---|---|
| Year | int | Üretim yılı |
| Month | int | Üretim ayı |
| ProductCode | string | Üretilen kartın kodu |
| ProductName | string | Üretilen kartın adı |
| Unit | UnitOfMeasure | SQL string değerinden enum |
| ProducedQuantity | decimal(38,3) | Üretim girişleri toplamı |
| WorkOrderCount | int | Ay/ürün için farklı iş emri belge sayısı |

`ReportService` view'ları LINQ ile sıralar. Yordam `FromSqlInterpolated($"EXEC dbo.sp_MonthlyProductionSummary @Year={year}")` ile parametreli çağrılır ve hemen `ToListAsync()` yapılır; `EXEC` üzerine SQL tarafında ek LINQ koşulu bindirilmez. `CsvExporter` alanları kaçışlayıp UTF-8 BOM, CRLF, `;` ve `tr-TR` sayı biçimiyle dışarı verir.

## Migrations ve veritabanını oluşturma

| Sıra / migration | Oluşturduğu nesneler |
|---|---|
| `20261204100833_InitialCreate` | Materials ve benzersiz kod indeksi |
| `20261204102107_AddBomAndSalesOrders` | BillOfMaterials, BomLines, Customers, SalesOrders; ilişkiler, indeksler ve CHECK kısıtları |
| `20261204103348_AddWorkOrdersAndStockMovements` | WorkOrders, StockMovements; ilişkiler, indeksler ve CHECK kısıtları |
| `20261204104529_AddReportViews` | İki rapor view'ı ve aylık üretim yordamı |

Windows'ta .NET 8 SDK ve SQL Server Express LocalDB kurulu olmalıdır. Depo kökünde:

```powershell
dotnet tool restore
dotnet run --project src/ErpDemo.Web
```

`Program.cs` önce `Database.Migrate()`, sonra `SeedData.InitializeAsync()` çalıştırır. İlk açılışta `ErpDemo` veritabanı ve SQL nesneleri oluşturulur; boş ilgili tablolara örnekler eklenir. Temiz kurulumda 15 malzeme, 4 müşteri, 6 BOM, 6 sipariş ve 8 iş emri vardır. Geçmiş üretim ve sevkiyatlar gerçek servislerle stok defterine yazılır. Mevcut kayıtlar her çalıştırmada sıfırlanmaz; seed bir şema/sürüm yükseltme mekanizması değildir.

Sadece şemayı uygulamak için:

```powershell
dotnet ef database update -p src/ErpDemo.Web
```

Bu komut seed çalıştırmaz; seed için uygulamayı açın. Demo verilerini baştan oluşturmak için uygulamayı durdurup aşağıdaki komutu çalıştırın; **mevcut veritabanındaki tüm veriler silinir**. Sonraki `dotnet run` şema ve seed'i yeniden oluşturur.

```powershell
dotnet ef database drop -p src/ErpDemo.Web
dotnet run --project src/ErpDemo.Web
```

Varsayılan HTTP adresi `http://localhost:5047/`, Swagger `http://localhost:5047/swagger` olur. `https` profili `https://localhost:7012` adresini de açar; yerel sertifika güveni için gerekirse `dotnet dev-certs https --trust` kullanılır.

## REST API

Swagger tüm ortamlarda `/swagger`, OpenAPI belgesi `/swagger/v1/swagger.json` yolundadır. Çağrı örnekleri [ErpDemo.Web.http](../src/ErpDemo.Web/ErpDemo.Web.http) içindedir. Dosyanın varsayılan `WO-2026-0001` emri temiz seed'de tamamlanmıştır; başarılı POST denemesi için numarayı henüz kullanılmamış `WO-2026-0008` olarak değiştirin.

### POST /api/uretim-bildirimi

`Content-Type: application/json`. Örnek, 2026'da oluşturulmuş temiz seed'de henüz tamamlanmamış `WO-2026-0008` içindir:

```json
{
  "isEmriNo": "WO-2026-0008",
  "miktar": 1,
  "istasyon": "Montaj-01"
}
```

| İstek alanı | Kural |
|---|---|
| `isEmriNo` | Zorunlu string, en fazla 30 karakter; mevcut iş emri numarası |
| `miktar` | Decimal, 0.001–999999999999999.999; servis ayrıca üç ondalık ve kalan miktar sınırını kontrol eder |
| `istasyon` | İsteğe bağlı string, en fazla 200 karakter; ürün giriş açıklamasına yazılır |
| `bildirimZamani` | İsteğe bağlı DateTime; örneğin `"2026-12-04T14:30:00"`. Yoksa sunucu zamanı kullanılır; sarf ve girişe aynı zaman yazılır |

**200 OK:** üretim başarılıdır. Örnekte emrin tamamı üretilir:

```json
{
  "basarili": true,
  "mesaj": "Üretim tamamlandı.",
  "isEmriNo": "WO-2026-0008",
  "uretilenToplam": 1,
  "kalan": 0,
  "durum": "Tamamlandı"
}
```

Kısmi başarıda mesaj `Üretim bildirildi.`, durum `Üretimde` olur; miktarlar toplam gerçekleşen ve kalan miktardır.

**400 Bad Request:** eksik alan, sıfır/negatif miktar, uzunluk veya JSON biçim hatası. `{"isEmriNo":"WO-2026-0008","miktar":0}` için temsili gövde:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Miktar": ["Pozitif bir miktar giriniz."]
  }
}
```

`[ApiController]` model doğrulamasında isteği otomatik durdurabilir; varsayılan başlık bu yüzden İngilizce olabilir. Controller'ın ek doğrulama yolundaki başlık `İstek alanlarını kontrol ediniz.` olur. `type`, `traceId` ve JSON çözümleme hata anahtarları framework yoluna göre değişebilir; örnekler değişken alanları göstermez. Üçten fazla ondalık, DTO aralığı içinde olsa bile servis kontrolünde **409** olur.

**404 Not Found:** `{"isEmriNo":"WO-YOK","miktar":1}` için:

```json
{
  "title": "İş emri bulunamadı.",
  "status": 404
}
```

**409 Conflict:** geçerli biçimdeki istek iş kuralını sağlayamıyor. Örneğin tamamlanmış emre yeniden bildirim:

```json
{
  "title": "Tamamlanmış veya iptal edilmiş iş emrine üretim bildirilemez.",
  "status": 409,
  "shortages": []
}
```

Temiz seed'de `{"isEmriNo":"WO-2026-0005","miktar":8}` isteği için stok eksikliği örneği:

```json
{
  "title": "Stok yetersiz, iş emri tamamlanamaz",
  "status": 409,
  "shortages": ["YM-004 — Sandalye iskeleti: 2,000 Adet eksik."]
}
```

`shortages` bileşen başına hata mesajlarını taşır; sayılar sunucunun Türkçe biçimindedir. Kalan miktarı aşma, geçersiz hassasiyet, eksik reçete veya kayıt çakışması da 409 üretir. Hata yanıtları `ProblemDetails`/`ValidationProblemDetails` biçimindedir; `basarili: false` alanı kullanılmaz.

### GET /api/is-emirleri/{isEmriNo}

Örnek: `GET /api/is-emirleri/WO-2026-0008`. Üretimden **önce** 200 yanıtı:

```json
{
  "basarili": true,
  "mesaj": "İş emri durumu.",
  "isEmriNo": "WO-2026-0008",
  "uretilenToplam": 0,
  "kalan": 1,
  "durum": "Planlandı"
}
```

Üretimden sonra toplam 1, kalan 0, durum Tamamlandı olur. Bulunamayan numara POST ile aynı 404 gövdesini döndürür. GET stok değiştirmez. Her iki uç nokta da kimlik doğrulamasızdır; bildirimlerde idempotency/tekrar önleme anahtarı yoktur.

## EDI aktarım servisinin tasarımı

1. `IntegrationController.Import`, boş olmayan ve en fazla 1 MB dosyayı alır; `OpenReadStream()` ile akışı `OrderImportService.ImportAsync(Stream, fileName)` metoduna verir. Dosya diske kaydedilmez. Multipart üst sınırı dosya limitine 64 KB ek pay içerir.
2. Servis uzantıya göre ayrıştırır. CSV, UTF-8 `StreamReader` ile okunur; kaynak metin belleğe alınır, `TextFieldParser` ile `;` ve tırnak kuralları çözülür. XML, DTD yasaklı ve `MaxCharactersInDocument = 1048576` ayarlı `XmlReader` üzerinden `XDocument` olarak yüklenir. Girdi stream tabanlıdır; sabit bellekle satır satır işleyen büyük dosya tasarımı değildir.
3. CSV başlığı tam eşleşmelidir. XML kökü `Siparisler`, doğrudan çocukları `Siparis` olmalıdır. Yapısal dosya hatalarında hiçbir sipariş kaydedilmez.
4. Müşteri ve malzeme kodları harfe duyarsız sözlüklere alınır. Her kayıtta müşteri/ürün varlığı, mamul türü, miktar, termin biçimi/bugün sınırı ve birleşik not uzunluğu denetlenir. Aynı satırdaki tüm hatalar toplanır.
5. Geçerli satırlar yeni Açık siparişlere dönüştürülür; hatalılar `RowErrors` içine gider. CSV'nin başlangıç satırı ve orijinal tırnak/boşlukları korunur; XML için kayıt sıra numarası ve yeniden yazılmış XML parçası saklanır. Dosya hatasında sıra 0'dır.
6. Geçerli kayıtların tamamı tek `SaveChangesAsync` ile transaction içinde kaydedilir. Bu, **doğrulama bakımından kısmi aktarım**dır: hatalı satırlar atlanır; geçerli grubun kaydı veritabanı hatası alırsa grup rollback olur. `Success = true` dosyanın işlendiğini anlatır; tüm satırların aktarıldığı anlamına gelmez, sıfır geçerli kayıt da olabilir.

Alanlar, örnek CSV/XML ve iş kuralları [fonksiyonel dokümanda](fonksiyonel-dokuman.md) yer alır. Servis standart EDIFACT/IDoc uygulaması değildir; dosya tekrarında mükerrer kontrolü yapmaz.

## Testler

Depo kökünde:

```powershell
dotnet test
```

| Test sınıfı | Kapsadığı kurallar |
|---|---|
| `MaterialTests` | Kritik eşikte eşitlik, negatif stok/eşik, geçersiz enum, Türkçe etiketler ve kültürde decimal doğrulama |
| `MaterialsControllerTests` | Tür+kod/ad araması, açılış stoğu, benzersiz kod, geçersiz form, düzenlemede stoğu koruma, bulunamayan kayıt ve silme mesajları |
| `DataTests` | Seed'in malzeme dağılımı ve tekrar çalışması, mevcut kullanıcı verisini koruma; SQL Server EF modelinde benzersizlik, enum dönüşümü, hassasiyet ve migration varlığı |
| `BomAndSalesTests` | BOM başlık türü, aynı bileşeni toplama, doğrudan kendini bileşen yapamama, başka BOM satırını silememe; sipariş ürün/tarih/miktar doğrulaması, Açık durumunda CRUD, salt okunur durumlar, müşteri/malzeme ilişki koruması, yıllık numaralandırma ve EF ilişki eşlemeleri |
| `ProductionTests` | Eksikte değişiklik olmaması, sarf+giriş ve tarihli bakiye, ihtiyaç/eksik hesabı, taşma sınırı, negatif stok, siparişten dönüşüm/iptal, sevkiyat, kısmi üretim ve geçişler, reçete zorunluluğu, açılış/düzeltme ve seed defter tutarlılığı |
| `IntegrationTests` | Anahtarsız rapor eşlemeleri; CSV/XML kısmi aktarım, ham hatalı kayıt, geçmiş termin/hassasiyet ve dosya hataları; MES 200/400/404/409 controller sonuçları, başarılı üretimde stok ve istasyon açıklaması; CSV BOM/kaçış/Türkçe sayı biçimi |
| `HomeControllerTests` | Seed üzerinden gösterge panelinin malzeme, kritik stok, açık ve geciken sipariş sayıları |
| `SmokeTests` | Test altyapısının çalıştığını gösteren basit aritmetik kontrol; iş kuralı testi değildir |

`TestDatabase` her test için ayrı EF InMemory veritabanı oluşturur; transaction desteklenmediği uyarısını bastırır. Bazı testler SQL Server sağlayıcısının model metadata'sını bağlantı açmadan inceler. Bu nedenle testler LocalDB gerektirmez; gerçek SQL transaction/rollback, SQL view/yordam çalışması veya HTTP middleware hattını uçtan uca doğrulamaz. Bunlar LocalDB üzerinde uygulama/Swagger ile ayrıca denenmelidir.

## Güvenlik notu

`appsettings.json` bağlantısı `(localdb)\\MSSQLLocalDB` üzerindeki `ErpDemo` veritabanına `Trusted_Connection=True` ile **Windows kimliği** kullanarak bağlanır; SQL kullanıcı parolası içermez. Proje ayarlarında gizli anahtar veya API parolası tanımlı değildir. `TrustServerCertificate=True` yerel geliştirme ayarıdır.

Demo kimlik doğrulama ve rol yetkilendirmesi içermez; `UseAuthorization()` bulunması tek başına erişim koruması sağlamaz. MVC POST formlarında anti-forgery doğrulaması vardır; bu, kullanıcı yetkilendirmesinin yerine geçmez. MES API herkese açıktır; API anahtarı/OAuth uygulanmamıştır. Swagger da ortamla sınırlandırılmamıştır.

Üretim ortamında kullanıcı/rol yönetimi, MES için API anahtarı veya OAuth, HTTPS ve güvenilir sertifika, gizli değerlerin ortam/secret store üzerinden yönetimi, erişimi sınırlandırılmış Swagger, tekrar bildirimlerini önleyen kimlik, hız sınırlama ve denetim kaydı eklenmelidir. API'nin gönderilen üretim zamanını kabul etmesi de ayrıca iş kuralıyla sınırlandırılmalıdır.

Mülakatta mimariyi anlatım: “Aynı üretim servisini hem MVC hem MES çağırıyor. Servis iş kurallarını denetliyor; transaction ile sarf ve girişi birlikte kaydediyor. EF modeli ilişkileri, hassasiyeti ve concurrency kontrollerini tanımlıyor. Raporlar iki SQL view ve bir parametreli saklı yordam üzerinden okunuyor; testler servis ve controller davranışlarını ayrı çalıştırıyor.”
