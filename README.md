# ERP-demo

.NET 8 MVC ve EF Core ile hazırlanmış, mobilya atölyesini örnek alan küçük üretim ERP demosu.
Arayüz ve doğrulama mesajları Türkçedir.

## Çalıştırma

Gereksinimler: .NET 8 SDK ve Windows üzerinde SQL Server Express LocalDB.
`appsettings.json` içindeki `ErpDb`, Windows kimlik doğrulaması kullanır; parola içermez.

```powershell
dotnet restore
dotnet tool restore
dotnet build
dotnet test
dotnet run --project src/ErpDemo.Web --launch-profile https
```

Başlangıçta `Database.Migrate()` şemayı oluşturur/günceller. Ardından `SeedData.InitializeAsync(db)`,
her tabloyu bağımsız kontrol eder: boşsa 15 malzeme, 6 ürün ağacı, 4 kurgusal müşteri ve
6 sipariş ekler; mevcut kartları değiştirmez. Örnek malzeme kodları yoksa ilgili reçete ve
siparişler atlanır. İki siparişin termini bugüne göre geçmiş, biri sevk edilmiş durumdadır.
Veritabanını önceden oluşturmak zorunlu değildir. LocalDB kurulu ve erişilebilir olmalıdır.

## Kodun yapısı

- `Models/`: malzeme kartı, tür ve ölçü birimi enumları, Türkçe enum adlarını okuyan yardımcı.
- `Data/`: EF Core bağlamı, benzersiz kod indeksi, decimal(18,3) miktarlar ve örnek veriler.
- `ViewModels/`: liste filtreleri, dashboard sayıları ve stok alanını bağlamayan düzenleme modeli.
- `Controllers/`: async CRUD, kod tekrarı kontrolü ve kullanıcıya anlaşılır hata mesajları.
- `Views/`: Bootstrap 5 ile Türkçe Razor sayfaları.
- `Services/`: numara üretimi, malzeme ihtiyacı, iş emri, üretim, stok ve sevkiyat kuralları.
- `Migrations/`: EF aracıyla üretilmiş InitialCreate, AddBomAndSalesOrders, AddWorkOrdersAndStockMovements ve model snapshot.
- `tests/ErpDemo.Tests/`: xUnit; EF InMemory ile SQL Server gerektirmeyen davranış testleri.

## Mülakatta anlatılabilecek ERP kuralları

Malzeme kartı stok kaleminin kimliğidir: hammadde satın alınır, yarı mamul üretimin ara çıktısıdır,
mamul ise satışa hazır üründür. Birim miktarın hangi ölçekte takip edildiğini belirler.

Açılış stoku yalnızca kart oluşturulurken girilir. Kart düzenlenirken stok sadece gösterilir;
POST isteğindeki stok değeri bağlanmaz ve mevcut stok güncellenmez. Gerçek ERP'de stok,
giriş/çıkış hareketlerinden değişir. Stok değişikliklerinin tamamını `InventoryService` yapar;
açılış stoğu da aynı kayıt içinde stok defterine eklenir.

Kritik seviye ikmal eşiğidir; mevcut stok bu seviyeye eşit veya daha düşükse kart sarı gösterilir.
Bu hesaplanan özellik veritabanına yazılmaz. Dashboard aynı karşılaştırmayı SQL sorgusunda kullanır.

Kod tekildir. Formda ön kontrol anlaşılır mesaj verir; veritabanındaki unique index,
eşzamanlı isteklerde de tekilliği korur. SQL Server 2601/2627 hataları Türkçe model hatasına çevrilir.
Silme işleminde ilişkili kayıt hataları kullanıcıya bildirilir. POST işlemleri antiforgery korumalıdır.

Miktarlar kayan nokta hatalarını önlemek için decimal ve üç ondalık basamakla saklanır.
Enumlar okunabilir string değerler olarak tutulur; Türkçe Display adları arayüzde kullanılır.
tr-TR kültüründe ondalık girişinde virgül kullanılır; istemci doğrulaması da buna uygundur.

## Migration ve doğrulama

İlk migration şu komutla üretilmiştir:

```powershell
dotnet ef migrations add InitialCreate -p src/ErpDemo.Web
```

Sonraki şema değişikliklerinde farklı bir migration adı kullanınız.
Testler seed tekrarını, kritik stok sınırını, filtreleri, stok korumasını, kod tekrarını,
silme hata mesajını ve dashboard sayılarını doğrular. SQL Server model eşlemeleri bağlantı
açılmadan kontrol edilir. InMemory, SQL Server unique index ve foreign key davranışını
uygulamaz; gerçek SQL Server eşzamanlılık/ilişki davranışları bu testlerin kapsamı dışındadır.

Bu proje ERP süreçlerini öğrenmek için geliştirilmiş bir demodur.

## Ürün ağaçları ve siparişler

Her mamul veya yarı mamulün tek ürün ağacı olabilir. Bileşen miktarı bir birim ürün içindir;
aynı bileşen tekrar eklendiğinde miktarı artırılır. Örnek masa ve sandalye reçeteleri yarı
mamul seviyelerini gösterir. İş emirleri yalnızca doğrudan bileşenleri açar.

Sipariş tek mamul içerir; gerçek ERP sistemlerinde sipariş satırları kullanılır. Sipariş
numarası `SO-2026-0001` biçiminde, kayıt yılının mevcut en büyük sırasından üretilir.
Numara üretimi ve kayıt SQL Server'da aynı serializable işlem içinde yapılır; unique index
tekilliği korur. Yalnızca açık siparişler düzenlenebilir ve silinebilir. Durum formdan alınmaz;
üretim ve sevk geçişleri servisler tarafından yapılır. Müşteri ve durum filtreleri,
termini geçen sipariş uyarıları ve dashboard sayaçları kullanılabilir.

```powershell
dotnet ef migrations add AddBomAndSalesOrders -p src/ErpDemo.Web
```

Yeni testler reçete satırı birleştirmeyi, kendi kendine bileşen yasağını, ilişkili kayıtların
korunmasını, sipariş numarası üretimini, tarih/miktar kurallarını, açık sipariş kısıtını,
filtreleri ve mevcut verileri koruyan bağımsız seed akışını doğrular.

## İş emirleri ve stok defteri

Açık siparişten iş emri oluşturulduğunda sipariş Üretimde durumuna geçer. Manuel iş emri
mamul veya yarı mamul için, dolu bir ürün ağacı varsa oluşturulabilir. İş emri numarası
`WO-2026-0001` biçimindedir. Henüz üretim yapılmamış planlı emir iptal edilebilir;
bağlı sipariş yeniden Açık olur. İptal edilmiş emir bağlantıları silme işleminde korunur.

İş emri detayı, kalan miktarın tek seviyeli malzeme ihtiyacını ve eksikleri gösterir.
Üretimi tamamla düğmesi kalan miktarı bildirir. `ProductionService.ReportProductionAsync`
kısmi üretim ve MES kaynağını da destekler. Eksik varsa hiçbir stok veya belge değişmez.
Sarf, ürün girişi ve iş emri güncellemesi tek transaction içinde kaydedilir. Kesirli sarf
üç basamakla ifade edilemiyorsa veya miktar depolama sınırını aşıyorsa işlem reddedilir.

Üretimdeki sipariş ancak yeterli mamul stoğu varsa sevk edilir; sipariş numarasıyla çıkış
hareketi oluşur. Stok düzeltmesinde neden zorunludur ve çıkış stok miktarını negatif yapamaz.
Stok hareketleri malzeme, hareket, kaynak ve tarih aralığıyla süzülür; en yeni 500 kayıt
gösterilir. Malzeme detayında son 20 hareket bulunur. Stok ve belge durumları EF concurrency
tokenlarıyla korunur; eşzamanlı değişiklikte kullanıcı sayfayı yenileyerek tekrar dener.

Yeni veritabanında dört ay önceki açılışlar, son üç aya yayılan beş tamamlanmış iş emri,
servisle kaydedilmiş sevkiyat, malzeme eksiği olan ve tamamlanabilir planlı emirler oluşturulur.
Seed dolu tabloları yeniden üretmez. Testler tüm kartların stok defteriyle tutarlılığını,
seed tekrarını, üretim/sevkiyat kurallarını, kısmi üretimi ve büyük miktar sınırını doğrular.
InMemory testlerinde `InMemoryEventId.TransactionIgnoredWarning` kapatılır; gerçek transaction
rollback ve SQL Server eşzamanlılık davranışı için LocalDB üzerinde ayrıca entegrasyon testi gerekir.

```powershell
dotnet ef migrations add AddWorkOrdersAndStockMovements -p src/ErpDemo.Web
```


## Modül 6–7: Raporlar ve entegrasyon

`/Reports` altında kritik stok, geciken siparişler ve yıl seçmeli aylık üretim raporları
bulunur. `AddReportViews` migration'ı `dbo.vw_CriticalStock`,
`dbo.vw_OverdueSalesOrders` ve `dbo.sp_MonthlyProductionSummary` SQL nesnelerini oluşturur;
Down metodu üçünü de kaldırır. Rapor tipleri keyless olup tablo oluşturmaz.
CSV indirmeleri UTF-8 BOM, noktalı virgül ve Türkçe sayı biçimi kullanır.
Farklı birimler ayrı toplanır; aylık farklı iş emri sayıları yıllık olarak toplanmaz.

`/Integration` sayfasına en fazla 1 MB UTF-8 CSV/XML yüklenebilir. CSV başlık satırı
`MusteriKodu;UrunKodu;Miktar;TerminTarihi;Not`, termin biçimi `yyyy-MM-dd` olmalıdır.
Miktar hem virgül hem nokta kabul eder. Geçerli kayıtlar tek SaveChanges ile kaydedilir;
hatalı kayıtlar satır/kayıt numarası ve tüm hatalarıyla gösterilir. XML bozuksa hiçbir
kayıt aktarılmaz. CSV satır numarası başlığı da sayar; XML numarası 1'den başlayan kayıt sırasıdır.
`wwwroot/samples/` örnekleri üç geçerli ve üç bilerek hatalı kayıt içerir (2027 terminleri).

MES uçları:
- `POST /api/uretim-bildirimi`: `isEmriNo`, `miktar`, isteğe bağlı `istasyon`, `bildirimZamani`.
- `GET /api/is-emirleri/{isEmriNo}`: güncel üretilen/kalan miktar ve durum.
- 400: alan doğrulaması, 404: bulunamayan iş emri, 409: iş kuralı veya stok yetersizliği.
  409 gövdesindeki `shortages` dizisi eksik bileşen açıklamalarını taşır.
- `/swagger`: tüm ortamlarda açık Türkçe API dokümanı. `ErpDemo.Web.http` örnek istekleri içerir.

MES bildirimi mevcut ProductionService üzerinden sarf ve mamul girişini aynı işlemde
kaydeder; giriş kaynağı MesReport, açıklaması istasyon bilgisidir. Demo API kimlik
doğrulaması içermez. InMemory testleri import, CSV kaçışları, API durum kodları ve
stok güncellemelerini doğrular; SQL view/yordam çalışması için LocalDB gerekir.
