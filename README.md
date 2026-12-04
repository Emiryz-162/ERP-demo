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

Başlangıçta `Database.Migrate()` şemayı oluşturur/günceller. Ardından `SeedData.Initialize(db)`,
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
- `Services/`: yıl ve sıra bazında sipariş numarası üreten test edilebilir servis.
- `Migrations/`: EF aracıyla üretilmiş InitialCreate, AddBomAndSalesOrders ve model snapshot.
- `tests/ErpDemo.Tests/`: xUnit; EF InMemory ile SQL Server gerektirmeyen davranış testleri.

## Mülakatta anlatılabilecek ERP kuralları

Malzeme kartı stok kaleminin kimliğidir: hammadde satın alınır, yarı mamul üretimin ara çıktısıdır,
mamul ise satışa hazır üründür. Birim miktarın hangi ölçekte takip edildiğini belirler.

Açılış stoku yalnızca kart oluşturulurken girilir. Kart düzenlenirken stok sadece gösterilir;
POST isteğindeki stok değeri bağlanmaz ve mevcut stok güncellenmez. Gerçek ERP'de stok,
giriş/çıkış hareketlerinden değişir. Stok hareketi modülü sonraki aşamada eklenecektir.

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
mamul seviyelerini gösterir. Modül 4 iş emirleri yalnızca doğrudan bileşenleri açacaktır.

Sipariş tek mamul içerir; gerçek ERP sistemlerinde sipariş satırları kullanılır. Sipariş
numarası `SO-2026-0001` biçiminde, kayıt yılının mevcut en büyük sırasından üretilir.
Numara üretimi ve kayıt SQL Server'da aynı serializable işlem içinde yapılır; unique index
tekilliği korur. Yalnızca açık siparişler düzenlenebilir ve silinebilir. Durum formdan alınmaz;
üretim ve sevk geçişleri sonraki modüllerde eklenecektir. Müşteri ve durum filtreleri,
termini geçen sipariş uyarıları ve dashboard sayaçları kullanılabilir.

```powershell
dotnet ef migrations add AddBomAndSalesOrders -p src/ErpDemo.Web
```

Yeni testler reçete satırı birleştirmeyi, kendi kendine bileşen yasağını, ilişkili kayıtların
korunmasını, sipariş numarası üretimini, tarih/miktar kurallarını, açık sipariş kısıtını,
filtreleri ve mevcut verileri koruyan bağımsız seed akışını doğrular.

