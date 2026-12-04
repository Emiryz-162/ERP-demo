# Fonksiyonel doküman

## Amaç ve kapsam

ERP, işletmenin sipariş, üretim ve stok bilgisini ortak kayıtlar üzerinden yönetir. Bu demo, masa, sandalye ve sehpa üreten bir mobilya atölyesini örnek alır. Amaç; bir müşteri talebinin üretim ihtiyacına, üretimin stok hareketine, teslimatın sevkiyat kaydına nasıl dönüştüğünü göstermektir.

Malzeme ve müşteri kartları, ürün ağaçları, satış siparişleri, iş emirleri, stok hareketleri, raporlar ve CSV/XML–MES entegrasyonları kapsamdadır. Kullanıcı arayüzü Türkçe sayı ve tarih biçimini kullanır; JSON sayılarında ondalık ayıracı noktadır.

## Uçtan uca iş akışı

1. **Malzeme kartı:** Kereste, masa tablası ve yemek masası gibi stok kalemleri tanımlanır.
2. **Ürün ağacı:** Bir masanın kaç tabla, ayak, vida, bağlantı plakası, tutkal ve vernik gerektirdiği yazılır.
3. **Müşteri siparişi:** Müşteri, tek mamul, miktar ve termin seçilir.
4. **İş emri:** Açık sipariş üretime aktarılır. Kalan üretimin doğrudan bileşen ihtiyaçları mevcut stokla karşılaştırılır.
5. **Üretim tamamlama:** Bileşenler stoktan düşer (**sarf**), üretilen ürün stoğa girer. İş emri güncellenir.
6. **Sevkiyat:** Sipariş miktarı mamul stoğundan çıkar; sipariş “Sevk edildi” olur.
7. **Raporlar:** Kritik stok, geciken sipariş ve aylık üretim sonuçları izlenir.

```mermaid
flowchart TD
    A["Malzeme kartı"] --> B["Ürün ağacı"]
    B --> C["Müşteri siparişi"]
    C --> D["İş emri ve malzeme ihtiyacı"]
    D --> E{"Bileşen stoğu yeterli mi?"}
    E -->|Hayır| F["Eksikleri incele; stok temin et veya yarı mamul üret"]
    F --> D
    E -->|Evet| G["Üretim tamamlama: sarf ve mamul girişi"]
    G --> H["Sevkiyat: mamul stok çıkışı"]
    H --> I["Raporlar"]
```

Stok temini burada satın alma modülü anlamına gelmez: demoda gerekçeli stok düzeltmesi veya ayrı yarı mamul iş emri kullanılır. İş emri siparişten bağımsız, stoka üretim için de açılabilir.

### Sipariş durumları

```mermaid
stateDiagram-v2
    state "Açık" as Acik
    state "Üretimde" as Uretimde
    state "Sevk edildi" as SevkEdildi
    [*] --> Acik
    Acik --> Uretimde: İş emri oluştur
    Uretimde --> Acik: Üretime başlanmamış iş emrini iptal et
    Uretimde --> SevkEdildi: Mamul stoğu yeterliyse sevk et
    SevkEdildi --> [*]
```

İş emrinin tamamlanması sipariş durumunu değiştirmez; sipariş sevkiyata kadar “Üretimde” kalır. Sevkiyat servisi bağlı iş emrinin tamamlanmasını ayrıca kontrol etmez; sipariş durumu ve eldeki mamul stoğunu kontrol eder. Bu nedenle mevcut mamul stoğuyla da sevkiyat yapılabilir.

### İş emri durumları

```mermaid
stateDiagram-v2
    state "Planlandı" as Planlandi
    state "Üretimde" as Uretimde
    state "Tamamlandı" as Tamamlandi
    state "İptal" as Iptal
    [*] --> Planlandi
    Planlandi --> Uretimde: Kısmi üretim bildir
    Uretimde --> Uretimde: Kalanın bir bölümünü bildir
    Uretimde --> Tamamlandi: Kalan üretimi bildir
    Planlandi --> Tamamlandi: Tek seferde tüm miktarı bildir
    Planlandi --> Iptal: Üretilen miktar sıfırken iptal et
    Tamamlandi --> [*]
    Iptal --> [*]
```

## Modüller ve iş kuralları

### 1. Malzeme kartları ve gösterge paneli

**Ekranlar:** Ana sayfa `/`, Malzemeler `/Materials`, kart oluşturma, düzenleme ve detay ekranları.

Kullanıcı kod/ad araması ve tür filtresiyle kartları bulur. Kartta kod, ad, hammadde/yarı mamul/mamul türü, birim, açılış stoğu ve kritik seviye bulunur. Detayda son 20 stok hareketi gösterilir. Ana sayfa malzeme, kritik stok, açık/geciken sipariş, planlı/üretimde iş emri ve bugünkü hareket sayılarını özetler.

- Kod zorunlu ve benzersizdir; ad zorunludur. Kod en fazla 30, ad 150 karakterdir.
- Stok ve kritik seviye negatif olamaz. Hareket ve üretim miktarları pozitif, en fazla üç ondalıklı ve `999999999999999.999` sınırı içinde olmalıdır; açılış stoğu sıfır olabilir.
- Stok yalnızca hareket kaydıyla değişir. Pozitif açılış stoğu da giriş hareketi oluşturur; kart düzenlemesinden gönderilen stok değeri kullanılmaz.
- `Stok <= kritik seviye` ise kart kritik kabul edilir; eşitlik de kapsamdadır.
- Siparişte kullanılan kart mamul türünde kalmalıdır. Ürün ağacı olan kart hammaddeye çevrilemez.
- Reçete, sipariş, iş emri veya stok hareketinde kullanılan malzeme silinemez.

### 2. Ürün ağaçları

**Ekranlar:** Ürün Ağaçları `/BillOfMaterials`, oluşturma ve detay ekranları.

Kullanıcı mamul veya yarı mamul için reçete açar; bir birim üretim başına bileşen miktarlarını ekler veya bileşeni çıkarır. Örneğin `MM-001` masa için `YM-001` tabla 1 adet ve `YM-002` ayak 4 adettir.

- Her ürünün en fazla bir ürün ağacı vardır; hammadde için ağaç açılamaz.
- Ürün kendisinin doğrudan bileşeni olamaz. Başka bir ağaca ait satır bu ağaçtan silinemez.
- Bileşen mevcut bir kart olmalıdır; türü yalnızca hammaddeyle sınırlı değildir.
- Aynı bileşen tekrar eklenirse yeni satır açılmaz, miktar mevcut satıra eklenir. Miktar pozitif ve en fazla üç ondalıklı olmalı; toplam sınırı aşmamalıdır.
- Ağaç silinince bileşen satırları da silinir. Aktif iş emri varken reçete değiştirme/silme kilidi veya reçete sürümleme yoktur.

### 3. Müşteriler, siparişler ve sevkiyat

**Ekranlar:** Müşteriler `/Customers`; Siparişler `/SalesOrders`, sipariş detayında **İş emri oluştur** ve **Sevk et**.

- Müşteri kodu ve firma adı zorunludur; kod benzersizdir. Siparişi olan müşteri silinemez.
- Sipariş mevcut müşteriye ve **tek mamule** bağlanır; yarı mamul/hammadde satış siparişinde seçilemez.
- Miktar pozitif ve en fazla üç ondalıklı olmalıdır. Termin sipariş tarihinden önce olamaz. Ekrandan geçmiş tarihli sipariş/termin girilebilir; EDI ayrıca terminin bugünden önce olmasını reddeder.
- Numara `SO-yıl-sıra` biçiminde otomatik üretilir; düzenlemede numara ve oluşturulma zamanı korunur.
- Yalnızca **Açık** sipariş düzenlenebilir veya silinebilir. Bağlı iş emri varsa yabancı anahtar ilişkisi silmeyi ayrıca engeller; iptal iş emri de ilişkili kayıttır.
- Yalnızca Açık siparişten iş emri oluşturulur; sipariş **Üretimde** olur. Bu durumdayken yeniden iş emri oluşturulamaz.
- Sevkiyat için durum **Üretimde** ve mamul stoğu sipariş miktarına yeterli olmalıdır. İşlem tek seferde tüm sipariş miktarını çıkarır ve durumu **Sevk edildi** yapar; tekrar sevk edilemez.
- Sevk edilmemiş ve termini bugünden önce olan sipariş gecikmiştir; bugünkü termin gecikmiş sayılmaz.

### 4. İş emirleri ve malzeme ihtiyacı

**Ekranlar:** İş Emirleri `/WorkOrders`, yeni iş emri ve detay ekranları; ayrıca sipariş detayından dönüşüm.

- Siparişten oluşturulan emirde ürün ve miktar siparişten alınır. Elle açılan emir siparişe bağlı değildir.
- Ürün mamul veya yarı mamul olmalı ve en az bir bileşeni olan ürün ağacı bulunmalıdır. Stok eksik olsa da iş emri planlanabilir.
- Numara `WO-yıl-sıra` biçimindedir. İlk durum **Planlandı**, üretilen miktar sıfırdır.
- İhtiyaç = birim reçete miktarı × kalan üretim; eksik = `max(0, ihtiyaç − mevcut stok)`.
- Hesap yalnızca doğrudan bileşenleri açar. Masa tablasının alt reçetesi otomatik açılmaz; gerekirse tabla için ayrı iş emri gerekir.
- Stok rezervasyonu yapılmaz. Ekrandaki yeterlilik anlık bilgidir; üretim sırasında yeniden kontrol edilir. Çok büyük ihtiyaçlar taşma oluşmadan reddedilir.
- Yalnızca **Planlandı** ve üretilen miktarı sıfır olan iş emri iptal edilir. Bağlı sipariş Üretimde ise Açık durumuna döner; iptal stok hareketi oluşturmaz.

### 5. Üretim ve stok hareketleri

**Ekranlar:** İş emri detayında **Üretimi tamamla**; Stok Hareketleri `/StockMovements`; **Stok düzeltme** `/StockMovements/Adjustment`.

- Ekrandaki tamamlama kalan miktarın tamamını üretir. Kısmi üretim MES API üzerinden bildirilebilir.
- Stok yetersizse iş emri tamamlanamaz. Eksik bileşenler mesajda gösterilir; sarf, mamul girişi ve iş emri değişikliği kaydedilmez.
- Bildirilen miktar pozitif, en fazla üç ondalıklı ve kalan miktardan küçük/eşit olmalıdır. Çarpım sonucu oluşan sarf miktarları da üç ondalıkla ifade edilebilmelidir.
- Her bileşene **Çıkış / İş emri sarfı**, ürüne **Giriş / İş emri üretim girişi** hareketi yazılır. MES'te ürün girişinin kaynağı **MES bildirimi** olur; sarf kaynağı değişmez.
- Kısmi üretimde durum **Üretimde**, kalan sıfırsa **Tamamlandı** olur; tamamlanma zamanı yalnızca bitişte yazılır. Tamamlanmış veya iptal edilmiş emre üretim bildirilemez.
- Stok hiçbir çıkışta negatife inemez. Sarf, ürün girişi ve iş emri güncellemesi birlikte kesinleşir; eşzamanlı değişiklikte kullanıcıdan yenilemesi istenir.
- Stok düzeltmesinde giriş/çıkış, miktar ve gerekçe seçilir; gerekçe zorunludur. Hareket belge numarası `ADJ` olur.
- Hareketlerde malzeme, yön, kaynak, belge numarası, zaman, miktar ve işlem sonrası bakiye izlenir. Malzeme/yön/kaynak/tarih filtreleri uygulanır; en yeni 500 kayıt gösterilir. Hareket düzenleme/silme ekranı yoktur.

### 6. Raporlar

**Ekranlar:** Raporlar `/Reports`; Kritik Stok, Geciken Siparişler, Aylık Üretim.

| Rapor | İş anlamı ve kural |
|---|---|
| Kritik stok | Stoğu kritik seviyeye eşit/altında olan kartlar; kritik seviyeye fark ve planlı/üretimde emirlerin kalan miktarından doğan doğrudan açık bileşen ihtiyacı. Açık ihtiyaç, kritik seviyeye farktan ayrı bir sütundur. |
| Geciken siparişler | Sevk edilmemiş, termini bugünden önceki siparişler; gecikme gün sayısı. |
| Aylık üretim | Seçilen yılda üretim/MES kaynaklı girişlerin ay ve ürün bazında toplamı; farklı iş emri belge sayısı. Kısmi üretimler de kendi hareket ayında sayılır. |

Üç rapor da CSV indirilebilir. Çıktı UTF-8 BOM, `;` ayıracı ve Türkçe sayı biçimi kullanır. Aylık rapor yılı 1–9998 arasında olmalıdır.

### 7. Entegrasyonlar

**Ekranlar:** Entegrasyon `/Integration` ve API / Swagger `/swagger`.

EDI müşteri siparişlerini dosyadan içeri alır. MES üretim sahasından gerçekleşen miktarı bildirir; ikisi farklı amaçlara hizmet eder.

## Entegrasyon senaryoları

### EDI: CSV ve XML sipariş aktarımı

Entegrasyon ekranında boş olmayan, en fazla 1 MB `.csv` veya `.xml` seçilir. Bu, özel bir demo formatıdır; doğrudan EDIFACT veya SAP IDoc dosyası okuyucusu değildir.

CSV başlıkları **aynı sırada ve yazımla** bulunmalıdır. UTF-8, `;` ayıracı ve beş alan kullanılır. Not içinde `;` varsa alan çift tırnağa alınır; alan içindeki çift tırnak `""` yazılır.

```csv
MusteriKodu;UrunKodu;Miktar;TerminTarihi;Not
M-001;MM-001;5;2027-01-15;Masa siparişi
M-002;MM-002;2,5;2027-02-15;"Örnek; kesirli miktar"
M-YOK;MM-001;1;2027-01-20;Bilinmeyen müşteri
```

XML kökü `Siparisler`, kayıtları `Siparis` olmalıdır. Alanlar aynı adları taşır; alan sırası önemli değildir. `Not` boş olabilir.

```xml
<?xml version="1.0" encoding="utf-8"?>
<Siparisler>
  <Siparis>
    <MusteriKodu>M-001</MusteriKodu>
    <UrunKodu>MM-001</UrunKodu>
    <Miktar>5</Miktar>
    <TerminTarihi>2027-01-15</TerminTarihi>
    <Not>Masa siparişi</Not>
  </Siparis>
</Siparisler>
```

Kurallar:

- Müşteri ve ürün kodları kayıtlı olmalıdır; kod araması büyük/küçük harfe duyarsızdır. Ürün mamul olmalıdır.
- Miktar pozitif, sınırlar içinde ve en fazla üç ondalıklı olmalıdır; `2,5` ve `2.5` kabul edilir, binlik ayıracı kullanılmaz.
- Termin `yyyy-MM-dd` biçiminde ve **bugün veya sonrası** olmalıdır. Örnekleri ileriki tarihte kullanırken terminleri güncelleyin.
- Sipariş tarihi aktarım günüdür; durum Açık, numara otomatik üretilir. Not, `EDI: dosya-adı` önekiyle saklanır; oluşan toplam metin en fazla 1000 karakterdir.
- Geçerli satırlar kaydedilir, hatalılar atlanır. Sonuçta toplam/aktarılan/hatalı sayıları, oluşan sipariş bağlantıları ve hatalı kayıtların ham verisi ile tüm hata mesajları gösterilir.
- CSV'de fiziksel başlangıç satırı, XML'de kayıt sırası raporlanır; `0` dosya hatasıdır. Yapısal XML hatası, yanlış başlık veya desteklenmeyen uzantıda aktarım yapılmaz. XML DTD kullanımına izin verilmez.
- Yeniden yükleme mükerrerlik kontrolü yapmaz; geçerli kayıtlar yeniden sipariş oluşturur.

Hazır dosyalar: `src/ErpDemo.Web/wwwroot/samples/siparisler-ornek.csv` ve `.xml`. Her biri altı kayıt içerir; terminler geçerli kaldığı sürece üçü aktarılır, üçü bilerek hatalıdır. Hata örnekleri: bilinmeyen müşteri, mamul olmayan ürün, negatif miktar ve bozuk tarih.

### MES: üretim bildirimi

2026'da oluşturulmuş temiz örnek veride `WO-2026-0008`, `MM-001` için 1 adetlik planlı ve tamamlanabilir emirdir. Henüz tamamlanmadıysa Swagger'da `POST /api/uretim-bildirimi` çağırın:

```json
{
  "isEmriNo": "WO-2026-0008",
  "miktar": 1,
  "istasyon": "Montaj-01"
}
```

Sunucu zamanı kullanılır; istenirse `bildirimZamani` gönderilir. Başarıda bileşenler düşer, masa stoğu 1 artar ve emir Tamamlandı olur. `GET /api/is-emirleri/WO-2026-0008` ile durum okunur. Aynı tamamlanmış emre tekrar bildirim iş kuralı hatasıdır. Başka yılda numaradaki yıl değişir.

## Kavram sözlüğü

| Kavram | Kısa açıklama |
|---|---|
| Malzeme kartı / ana veri | Stok kaleminin kod, ad, tür ve birim gibi ortak tanımı. İşlem belgeleri bu karta bağlanır. |
| Hammadde | Üretimde kullanılan temel girdi; örneğin kereste veya tutkal. |
| Yarı mamul | Üretilmiş ama başka üretimde bileşen olarak kullanılacak ürün; örneğin masa tablası. |
| Mamul | Satışa hazır ürün; örneğin yemek masası. |
| BOM | Bill of Materials; bir birim ürünün bileşen ve miktarlarını gösteren ürün ağacı/reçete. |
| MRP | Material Requirements Planning; üretim talebinden malzeme ihtiyacını hesaplama. Demoda tek seviyeli ihtiyaç ve eksik kontrolüdür. |
| İş emri | Hangi üründen ne kadar üretileceğini ve gerçekleşmesini izleyen üretim belgesi. |
| Sarf | Üretimde kullanılan bileşenin stoktan tüketim çıkışı. |
| Stok hareketi / fişi | Giriş veya çıkışın miktar, zaman ve kaynak belgeyle izlenebilir kaydı. Demoda ayrı fiş başlığı yerine hareket satırları vardır. |
| Kritik stok | Stoğun belirlenen ikmal eşiğine eşit veya altında olması. |
| Termin | Siparişin hedef teslim tarihi. |
| EDI | Firmalar arası ticari belgelerin elektronik aktarımı; demoda CSV/XML sipariş dosyaları. |
| MES | Üretim sahasını izleyen yürütme sistemi; demoda ERP'ye üretim gerçekleşmesi gönderen istemciyi temsil eder. |
| Sevkiyat | Siparişin teslim için stoktan çıkarılması ve sevk durumuna alınması. |

## Bu demoda basitleştirilenler

- Ürün ağaçları yarı mamullere bağlanabilir; ihtiyaç açılımı tek seviyelidir. Çok seviyeli MRP, otomatik alt iş emri ve kapasite planlama yoktur.
- Her siparişte tek ürün vardır. Çok satırlı sipariş, kısmi sevkiyat, iade ve faturalama yoktur.
- Satın alma ve tedarikçi yönetimi yoktur; eksiklerin tedariki otomatik sipariş oluşturmaz.
- Maliyetlendirme, muhasebe, fiyat, para birimi ve vergi hesabı yoktur.
- Tek stok bakiyesi tutulur; depo/konum, lot/seri, birim dönüşümü ve stok rezervasyonu yoktur.
- Reçete sürümü, dolaylı döngü denetimi, rota, operasyon, işçilik ve fire takibi yoktur. Üretim güncel reçeteyi kullanır.
- EDI özel CSV/XML formatıdır; standart mesaj eşleme, dış sistem sipariş kimliği ve mükerrer önleme yoktur.
- MES bildirimi için tekrarları ayırt eden işlem kimliği yoktur; kısmi bildirimlerin yeniden gönderilmesi kalan miktar uygunsa yeniden üretim sayılabilir.
- Kimlik doğrulama, kullanıcı rolleri, MES API anahtarı/OAuth ve kullanıcı bazlı denetim izi yoktur.

Mülakatta anlatım: “Siparişi iş emrine çeviriyorum; reçeteden kalan üretimin malzeme ihtiyacını hesaplıyorum. Stok yeterliyse sarf ve ürün girişini aynı veritabanı işleminde kaydediyorum. Sevkiyat mamulü stoktan çıkarıyor; raporlar bu ortak kayıtları kullanıyor. Bu bir süreç demosu; tam bir ticari ERP değil.”
