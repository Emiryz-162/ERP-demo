# ERP-demo

ASP.NET Core + SQL Server ile üretim, stok ve sipariş yönetimi demo ERP'si

> **Not:** Bu proje ERP süreçlerini öğrenmek için geliştirilmiş bir demodur.

## Projenin amacı

Bir mobilya atölyesinde müşteri siparişinin iş emrine, reçetedeki bileşenlerin üretim sarfına ve mamulün sevkiyata dönüşmesini gösterir. ERP'ye yeni başlayan geliştiricinin süreci çalıştırarak öğrenmesi ve mülakatta iş kurallarıyla birlikte anlatması amaçlanır. Ticari bir ERP'nin tüm kapsamını içermez.

## Ekran görüntüleri

| | |
|---|---|
| ![Ana sayfa / gösterge paneli](docs/img/01-anasayfa.png)<br>Ana sayfa / gösterge paneli | ![Malzeme kartları](docs/img/02-malzemeler.png)<br>Malzeme kartları |
| ![Ürün ağacı](docs/img/03-urun-agaci.png)<br>Ürün ağacı | ![Müşteri siparişleri](docs/img/04-siparisler.png)<br>Müşteri siparişleri |
| ![İş emri – malzeme ihtiyacı ve eksikler](docs/img/05-is-emri-eksik.png)<br>İş emri – malzeme ihtiyacı ve eksikler | ![Stok hareketleri](docs/img/06-stok-hareketleri.png)<br>Stok hareketleri |
| ![Kritik stok raporu](docs/img/07-rapor-kritik-stok.png)<br>Kritik stok raporu | ![EDI içe aktarma sonucu](docs/img/08-edi-ice-aktarma.png)<br>EDI içe aktarma sonucu |
| ![MES API – Swagger](docs/img/09-swagger.png)<br>MES API – Swagger | ![Açık tema](docs/img/10-acik-tema.png)<br>Açık tema |

## Arayüz ve tasarım

- Sol tarafta gruplu menü (Ana veriler, Operasyon, Analiz ve entegrasyon); mobilde açılır çekmeceye dönüşür.
- Açık ve koyu tema: varsayılan olarak işletim sistemi ayarını izler, menüdeki düğmeyle değiştirilir ve tarayıcıda hatırlanır.
- Uygulamaya özel çizilmiş SVG ikon seti (`wwwroot/img/icons.svg`); ikon kütüphanesi veya emoji kullanılmaz.
- Tasarım, [Impeccable](https://impeccable.style) tasarım skill'i ile yapıldı; renkler, tipografi ve bileşenler [DESIGN.md](DESIGN.md) dosyasında belgelenmiştir.

## Özellikler / modüller

Son sütun, kavramları tanımak için süreç benzetmesidir; demo SAP/Logo/Netsis ile doğrudan entegre değildir.

| Modül | Ne yapar | Gerçek ERP'deki karşılığı |
|---|---|---|
| 1. Malzeme kartları | Hammadde/yarı mamul/mamul, birim, açılış ve kritik stok; kod/ad araması | SAP MM Material Master (`MM01`); Logo/Netsis malzeme veya stok kartı |
| 2. Ürün ağacı | Birim ürünün bileşenlerini ve miktarlarını tanımlar | SAP PP BOM (`CS01`); Logo/Netsis ürün reçetesi |
| 3. Müşteri ve sipariş | Müşteri kartı, tek mamullü satış siparişi, termin ve sevkiyat | SAP SD Sales Order (`VA01`); Logo/Netsis satış siparişi ve sevk süreci |
| 4. İş emri / ihtiyaç | Siparişten veya stoka iş emri; doğrudan bileşen ihtiyacı ve eksik kontrolü | SAP PP Production Order (`CO01`) ve MRP'nin basit ihtiyaç hesabı; Logo/Netsis iş emri |
| 5. Üretim ve stok hareketleri | Bileşen sarfı, ürün girişi, sevkiyat çıkışı, gerekçeli düzeltme ve bakiye | SAP MM Goods Movement (`MIGO`), 261 sarf / 101 üretim girişi / 601 teslimat çıkışı; Logo/Netsis stok fişleri |
| 6. Raporlar | Kritik stok, geciken sipariş, aylık üretim ve CSV indirme | SAP stok/termin/üretim raporları; Logo/Netsis stok ve sipariş analizleri |
| 7. EDI ve MES | CSV/XML sipariş aktarımı; REST ile kısmi/tam üretim bildirimi | EDI'de EDIFACT `ORDERS` / SAP IDoc yaklaşımı; MES'te ISA-95 seviye 3 ve üretim geri bildirimi (`CO11N`) |

Demodaki hareketler SAP hareket kodlarını saklamaz; 261/101/601 iş anlamını karşılaştırmak içindir. SAP'de 601 genellikle SD teslimat sürecinde oluşur. CSV/XML özel demo formatıdır, EDIFACT/IDoc ayrıştırıcısı değildir. MES bağlantısı da tam bir MES uygulaması değildir. Kavramsal başvuru: [SAP stok hareketleri](https://help.sap.com/doc/dfc475a45f9945ada685357999a7ee30/4.4/en-US/SAPIM44_Configuration.pdf), [SAP EDI mesajları](https://help.sap.com/saphelp_ewm900/helpdata/en/35/26b59aafab52b9e10000009b38f974/content.htm), [ISA-95 katmanları](https://www.isa.org/standards-and-publications/isa-standards/isa-95-standard).

## Veri modeli

Malzeme hem satılan/üretilen ürün hem reçete bileşeni olabilir. İş emri siparişe bağlı veya bağımsızdır. Aşağıdaki diyagram teknik dokümanla aynıdır; ayrıntılı sütun türleri ve kısıtlar orada açıklanır.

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

## Teknolojiler

- .NET 8 / ASP.NET Core MVC, Razor Views, C#
- Entity Framework Core 8.0.22, SQL Server Express LocalDB, migrations
- SQL view ve saklı yordam; transaction ve iyimser eşzamanlılık kontrolü
- Bootstrap, jQuery ve Türkçe yerelleştirme
- REST JSON API, Swagger / OpenAPI (Swashbuckle)
- xUnit ve EF Core InMemory test altyapısı

## Kurulum ve çalıştırma

**Gereksinimler:** Windows, .NET 8 SDK ve SQL Server Express LocalDB (`MSSQLLocalDB`). Bağlantı `appsettings.json` içindeki `ErpDb` anahtarıyla Windows kimliğini kullanır; parola gerektirmez.

1. Depoyu klonlayıp kök dizine geçin:

   ```powershell
   git clone https://github.com/Emiryz-162/ERP-demo.git
   cd ERP-demo
   ```

2. Yerel EF aracını yükleyip uygulamayı başlatın:

   ```powershell
   dotnet tool restore
   dotnet run --project src/ErpDemo.Web
   ```

   İlk çalıştırmada `Database.Migrate()` şemayı ve SQL rapor nesnelerini oluşturur; `SeedData` boş ilgili tablolara örnek kayıtları ekler. Ayrıca elle veritabanı oluşturmanız gerekmez. Temiz seed: 15 malzeme, 4 müşteri, 6 ürün ağacı, 6 sipariş, 8 iş emri ve üretim/sevkiyat geçmişi. Yeniden başlatma mevcut verileri sıfırlamaz.

3. Ana sayfayı `http://localhost:5047/`, API arayüzünü `http://localhost:5047/swagger` adresinde açın. HTTPS için `dotnet run --project src/ErpDemo.Web --launch-profile https` kullanın; adres `https://localhost:7012/` olur. Gerekirse geliştirme sertifikasına `dotnet dev-certs https --trust` ile güvenin.

**Veritabanını sıfırlama:** Uygulamayı durdurun. Aşağıdaki işlem `ErpDemo` veritabanındaki tüm verileri siler; sonraki açılış temiz seed oluşturur.

```powershell
dotnet ef database drop -p src/ErpDemo.Web
dotnet run --project src/ErpDemo.Web
```

**Testleri çalıştırma:**

```powershell
dotnet test
```

**Aktarım örnekleri:** [CSV](src/ErpDemo.Web/wwwroot/samples/siparisler-ornek.csv) ve [XML](src/ErpDemo.Web/wwwroot/samples/siparisler-ornek.xml) dosyaları Entegrasyon ekranından da indirilebilir. Her dosyada üç geçerli ve üç bilerek hatalı kayıt vardır; terminler bugünden önceyse ilgili satırlar da reddedilir. 2027 tarihli örnekleri daha sonra kullanırken terminleri güncelleyin. API çağrı şablonları [ErpDemo.Web.http](src/ErpDemo.Web/ErpDemo.Web.http) dosyasındadır.

## Örnek senaryo: 5 dakikada demo

Aşağıdaki sıra **2026 yılında oluşturulmuş temiz seed** içindir; başka yılda `SO`/`WO` numaralarındaki yılı değiştirin. Önceden yapılan işlemler stok ve durumları değiştirebilir.

1. **Ana veriyi tanıyın.** Malzemeler'de `MM-001` yemek masasını, Ürün Ağaçları'nda reçetesini açın. Bir masa 1 tabla, 4 ayak, 16 vida, 4 bağlantı plakası, 0,2 kg tutkal ve 0,5 litre vernik kullanır. Tabla/ayağın kendi reçetesi vardır; ihtiyaç hesabı bunları otomatik açmaz.
2. **Eksik kontrolünü gösterin.** İş Emirleri'nde `WO-2026-0007` emrini açın: 24 sehpa için ayak ve vernik eksiği vardır. `WO-2026-0005` ise planlı 8 sandalye içindir; 6 iskelet bulunduğundan 2 iskelet eksiktir. Bu emirler kalan miktarın tamamı için tamamlanamaz.
3. **Ekrandan üretimi tamamlayın.** Yeni iş emri açıp `MM-001`, miktar **1**, başlangıç bugün seçin. Yeni emrin detayında **Üretimi tamamla** düğmesine basın. Sarf çıkışları, masa girişi ve Tamamlandı durumunu inceleyin. Böylece seed'deki `WO-2026-0008` MES denemesi için planlı kalır; iki adet tek masalık üretime yetecek bileşen vardır.
4. **Sipariş sevk edin.** Siparişler'de `SO-2026-0002` (8 sandalye, Üretimde) detayından **Sevk et** seçin. Mamul sandalye stoğu 16'dan 8'e iner; sipariş Sevk edildi olur. Servis mamul stoğu ve sipariş durumunu kontrol eder; bağlı iş emrinin tamamlanmasını ayrıca aramaz.
5. **EDI aktarın.** Entegrasyon'da örnek CSV'yi yükleyin. Terminler geçerliyse 6 kaydın 3'ü sipariş olur; diğer 3 kaydın ham verisini ve hatalarını gösterin. Tekrar yükleme yeni siparişler oluşturur; mükerrer kontrolü yoktur.
6. **MES üretimi bildirin.** Swagger'da `POST /api/uretim-bildirimi` için aşağıdaki gövdeyi gönderin. `WO-2026-0008` seed'de 1 masa için planlıdır; üçüncü adımda farklı emir kullanıldığı için bu çağrı başarılı olur.

   ```json
   {
     "isEmriNo": "WO-2026-0008",
     "miktar": 1,
     "istasyon": "Montaj-01"
   }
   ```

   `200` yanıtında `uretilenToplam: 1`, `kalan: 0`, `durum: "Tamamlandı"` görünür. `GET /api/is-emirleri/WO-2026-0008` ile kontrol edin. Aynı tamamlanmış emre tekrar POST `409` döndürür. `.http` dosyasının varsayılan `WO-2026-0001` emri tamamlanmıştır; başarılı denemede yukarıdaki numarayı kullanın.

7. **Sonucu raporlayın.** Stok Hareketleri'nde sarf, üretim girişi, MES girişi ve sevkiyat kaynaklarını filtreleyin. Kritik Stok, Geciken Siparişler ve Aylık Üretim raporlarını açıp CSV indirin. MES çağrısında zaman verilmediğinden üretim bugünün ayına yazılır.

## Proje yapısı ve belgeler

```text
ERP-demo.sln
src/ErpDemo.Web/
├── Api/                 # MES uç noktaları
├── Controllers/         # MVC ekran işlemleri
├── Data/                # EF bağlamı ve örnek veriler
├── Migrations/          # Şema ve SQL rapor nesneleri
├── Models/              # Varlıklar, enum'lar, rapor sonuçları
├── Services/            # İş kuralları
├── ViewModels/          # Ekran modelleri
├── Views/               # Razor görünümleri
└── wwwroot/samples/     # CSV/XML örnekleri
tests/ErpDemo.Tests/      # xUnit testleri
docs/                    # Dokümanlar ve görüntüler
```

- [Fonksiyonel doküman](docs/fonksiyonel-dokuman.md): ekranlar, iş akışı, kurallar, EDI/MES senaryoları, kavram sözlüğü ve demo sınırları.
- [Teknik doküman](docs/teknik-dokuman.md): mimari, tüm sütunlar/ilişkiler, SQL nesneleri, migrations, API örnekleri ve test kapsamı.

## Testler

xUnit testleri malzeme doğrulama ve stok korumasını, BOM/sipariş kurallarını, ihtiyaç ve eksik hesabını, kısmi/tam üretimi, iptali, sevkiyatı, stok defteri tutarlılığını, seed'in tekrar çalışmasını, CSV/XML kısmi aktarımı ve MES başarı/hata sonuçlarını kapsar. Rapor eşlemeleri ve CSV çıktısı da kontrol edilir.

Testler EF InMemory kullanır; SQL Server model metadata'sını inceleyen kontroller de vardır. Gerçek SQL view/yordam çalışması, transaction rollback ve HTTP hattı uçtan uca test edilmez. `dotnet test` LocalDB gerektirmez; bu sınırlar teknik dokümanda açıklanır.

## Geliştirme notu

Proje yapay zekâ destekli kodlamayla geliştirildi; Claude Code planlama, inceleme ve test süreçlerinde, Codex kod yazımında kullanıldı.

## Yol haritası / Planlanan geliştirmeler

- Kimlik doğrulama ve kullanıcı rolleri
- Çok seviyeli MRP
- Satın alma siparişleri
- Maliyetlendirme
- Lot/seri takibi
- MES API anahtarı
