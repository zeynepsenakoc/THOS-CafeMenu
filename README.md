# CafeMenuApp - Cafe Menü Yönetim Sistemi

## Proje Hakkında
ASP.NET Core MVC ile geliştirilmiş, SQL Server veritabanı kullanan bir cafe menü yönetim sistemidir. Admin paneli üzerinden kategori ve ürün CRUD işlemleri yapılabilir, müşteri panelinden menü görüntülenebilir.

## Teknolojiler
- ASP.NET Core MVC (.NET 9)
- Entity Framework Core 9 (Code-First)
- Microsoft SQL Server 2022 (Docker)
- Bootstrap 5
- Chart.js
- MemoryCache

## Kurulum

### Gereksinimler
- .NET 9 SDK
- Docker Desktop

### Adımlar
1. SQL Server container başlatın:
```bash
docker run -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD=CafeMenu123! -p 1433:1433 --name sqlserver -d mcr.microsoft.com/mssql/server:2022-latest
```

2. Migration uygulayın:
```bash
cd CafeMenuApp
dotnet ef database update
```

3. Uygulamayı çalıştırın:
```bash
dotnet run
```

4. Tarayıcıda açın: `http://localhost:5282`
5. Admin giriş: `admin` / `Admin123!`
6. İşletme Yöneticisi (Mola Kafe): - Kullanıcı Adı: aliyilmaz
Şifre: 123.
(Sadece kendi kafesinin menüsünü, logolarını ve özelliklerini yönetebilir.)

## Veritabanı Tasarımı
- Cafes: İşletme profilleri, logo yolları (LogoPath) ve aktiflik durumları.
- Categories: Kategori yönetimi, self-referencing (alt kategori desteği) ve CreatorUserId ile tenant izolasyonu.
- Products: Ürün yönetimi, görsel yükleme desteği ve stok kontrolü (IsActive).
- Properties: Key-Value yapısında esnek özellik tanımı (Örn: Süt Tipi -> Badem Sütü) ve işletmeye özel havuz (CreatorUserId).
- ProductProperties: Ürün-özellik many-to-many ilişkisi.
- Users: Hash/Salt ile güvenli şifre saklama, CafeId ile işletme bağlamı.

## Güvenlik ve Veri Bütünlüğü
- SQL Server Stored Procedure: SHA2_512 + UNIQUEIDENTIFIER Salt ile şifre hashleme, uygulama katmanından tamamen izole edilmiştir.
- Soft Delete & İlişkisel Koruma: Silinen kafeler, ürünler veya kategoriler veritabanından fiziksel olarak silinmez (RemoveRange yerine IsDeleted = true ve IsActive = false kullanılır).
- Dosya Yükleme Güvenliği: Logo ve ürün görseli yüklemelerinde sıkı uzantı (whitelist: .jpg, .png, .webp vb.) ve sunucu yorulmasını engelleyen Maksimum 2MB dosya boyutu kontrolü uygulanır.
- ValidateAntiForgeryToken ile CSRF koruması.
- Session tabanlı kimlik doğrulama ve rol (Süper Admin / İşletme) kontrolü.

## Cache Stratejisi (5 Milyon Ürün Senaryosu)

### Problem
Product tablosunda 5 milyon kayıt bulunmaktadır. Bu kayıtların tamamını her istekte veritabanından çekmek hem SQL Server'a hem ağ trafiğine ciddi yük bindirir. Tüm veriyi tek seferde belleğe almak ise ~2-3 GB RAM tüketir ki bu da kabul edilemez.

### Çözüm: Sayfa Bazlı MemoryCache + Composite Key

Uygulamamızda şu strateji uygulanmıştır:

**1. Sayfalama (Pagination)**
Kullanıcıya tek seferde 20 ürün gösterilir. SQL Server'dan sadece ilgili sayfa çekilir:
```sql
SELECT * FROM Products WHERE IsDeleted=0 ORDER BY ProductName OFFSET 0 ROWS FETCH NEXT 20 ROWS ONLY
```
Bu sorgu 5 milyon kayıtta bile <50ms sürer (index varsa).

**2. Composite Cache Key**
Her sayfa + kategori kombinasyonu ayrı cache key ile saklanır:

menu_{categoryId}{page}{pageSize}
Örnek: menu_3_1_20, menu_null_5_20, menu_7_2_50

Bu sayede sadece görüntülenen sayfalar cache'e alınır, 5 milyon kaydın tamamı değil.

**3. Expiration Politikası**
- AbsoluteExpiration: 5 dakika → Veri en fazla 5 dakika eski olabilir
- SlidingExpiration: 2 dakika → Kimse bakmıyorsa 2 dakikada cache'ten düşer
- Bu kombinasyon ile aktif sayfalar hızlı servis edilir, pasif sayfalar bellek israf etmez

**4. Thread Safety**
IMemoryCache.TryGetValue pattern'i kullanılır. Bu pattern thread-safe'tir, concurrent request'lerde race condition oluşmaz.

**5. Cache Invalidation**
Admin panelden ürün eklendiğinde/güncellendiğinde/silindiğinde ilgili cache key'leri invalidate edilir. Bu sayede müşteri panelde eski veri gösterilmez.

**6. SQL Server Optimizasyonu**
5 milyon kayıtta performans için:
- CategoryId üzerine non-clustered index
- (CategoryId, ProductName, Price) covering index
- IsDeleted filtered index (WHERE IsDeleted=0)

**7. Ölçeklendirme Yolu**
Mevcut implementasyon IMemoryCache (in-process) kullanır. Horizontal scale gerektiğinde:
- IMemoryCache → IDistributedCache (Redis) interface değişikliği yeterlidir
- Redis ile birden fazla uygulama instance'ı aynı cache pool'unu paylaşır
- Cache key yapısı değişmez, sadece provider değişir

### Bellek Hesabı
- Sayfa başına 20 ürün × ~1KB = ~20KB per cache entry
- Aktif 100 farklı sayfa cache'te olsa = ~2MB
- 5 milyon kaydın tamamı yerine sadece aktif sayfalar bellekte → %99.9 tasarruf

5 milyon kayıt senaryosunda sayfalama kritiktir. Tüm veriyi cache'e almak yerine sayfa bazlı cache ile bellek tüketimi kontrol altında tutulur. SQL tarafında CategoryId ve Price alanlarına covering index eklenerek sorgu performansı artırılır.

## Multitenancy Yaklaşımı
Tek veritabanı, TenantId kolonu ile filtreleme stratejisi önerilir:
- Her tabloya TenantId eklenir
- EF Core Global Query Filter ile otomatik filtreleme
- Subdomain bazlı tenant çözümleme (ornek: ankara.cafemenu.com)
- Avantaj: Düşük maliyet, kolay bakım
- Alternatif: Tenant başına ayrı veritabanı (yüksek izolasyon, yüksek maliyet)

## CI/CD Pipeline Açıklaması
GitHub Actions ile CI/CD pipeline önerisi:

### CI (Continuous Integration)
1. **Trigger:** main branch'e push veya PR açıldığında tetiklenir
2. **Build:** `dotnet build` ile proje derlenir
3. **Test:** `dotnet test` ile birim testler çalıştırılır
4. **Code Analysis:** SonarQube veya dotnet format ile kod kalitesi kontrol edilir

### CD (Continuous Deployment)
1. **Docker Image:** Dockerfile ile uygulama containerize edilir
2. **Registry Push:** Image, Azure Container Registry veya Docker Hub'a push edilir
3. **Deploy:** Azure App Service, AWS ECS veya Kubernetes'e deploy edilir
4. **Health Check:** Deployment sonrası endpoint kontrolü yapılır
5. **Rollback:** Hata durumunda önceki versiyona otomatik geri dönüş

### Örnek GitHub Actions Workflow
```yaml
name: CI/CD Pipeline
on:
  push:
    branches: [main]
  pull_request:
    branches: [main]

jobs:
  build-and-deploy:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '9.0.x'
      - name: Restore
        run: dotnet restore
      - name: Build
        run: dotnet build --no-restore
      - name: Test
        run: dotnet test --no-build
      - name: Publish
        run: dotnet publish -c Release -o ./publish
      - name: Docker Build & Push
        run: |
          docker build -t cafemenuapp:latest .
          docker push registry/cafemenuapp:latest
```

## GitHub Copilot Kullanımı
Geliştirme sürecinde GitHub Copilot aşağıdaki alanlarda kullanılmıştır:

1. **Model Oluşturma:** Entity class'larının Data Annotation attribute'lerinin hızlı yazımı
2. **DbContext Konfigürasyonu:** Fluent API ile ilişki tanımlamalarında öneri desteği
3. **Controller Action'ları:** CRUD action pattern'lerinin otomatik tamamlanması
4. **View Scaffolding:** Razor view'larında form ve tablo yapılarının hızlı oluşturulması
5. **LINQ Sorguları:** Include, Where, OrderBy gibi EF Core sorgularının önerilmesi
6. **JavaScript:** Chart.js konfigürasyonu ve fetch API kullanımında yardım
7. **Stored Procedure:** Hash/Salt SQL sorgularının yazımında destek