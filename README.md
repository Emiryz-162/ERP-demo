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
malzeme tablosu boşsa 15 örnek kayıt ekler; mevcut kartları değiştirmez.
Veritabanını önceden oluşturmak zorunlu değildir. LocalDB kurulu ve erişilebilir olmalıdır.

## Kodun yapısı

- `Models/`: malzeme kartı, tür ve ölçü birimi enumları, Türkçe enum adlarını okuyan yardımcı.
- `Data/`: EF Core bağlamı, benzersiz kod indeksi, decimal(18,3) miktarlar ve örnek veriler.
- `ViewModels/`: liste filtreleri, dashboard sayıları ve stok alanını bağlamayan düzenleme modeli.
- `Controllers/`: async CRUD, kod tekrarı kontrolü ve kullanıcıya anlaşılır hata mesajları.
- `Views/`: Bootstrap 5 ile Türkçe Razor sayfaları.
- `Services/`: sonraki modüllerin iş kuralları için ayrılmıştır.
- `Migrations/`: EF aracıyla üretilmiş InitialCreate ve model snapshot.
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

