# ERP-demo uygulama planı

Sabit mimari: .NET 8 MVC, SQL Server LocalDB, EF Core 8 ve Bootstrap 5.
Kod okunabilir tutulur; ekranlar ve ERP açıklamaları Türkçedir.

1. Çözüm, MVC ve xUnit projeleri, yerel EF aracı ve paket başvuruları oluşturulur.
2. Material, enumlar ve GetDisplayName; decimal(18,3), benzersiz kod ve string enum eşlemeleri eklenir.
3. DbContext ve boş tabloya 15 mobilya malzemesi ekleyen idempotent seed yazılır.
4. Ayrı Create/Edit view modelleri ile Edit üzerinden stok değişikliği engellenir.
5. Async CRUD, GET filtreleri, Türkçe doğrulama ve veritabanı hataları uygulanır.
6. Türkçe Razor ekranları, dashboard, navbar, bildirimler ve tr-TR kültürü eklenir.
7. InitialCreate migration üretilir. Seed, kritik stok, filtreleme, kod tekrarı ve stok koruması test edilir.
8. Çözüm build ve test ile doğrulanır. Uygulama başlatılmaz, commit yapılmaz.
