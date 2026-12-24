# SAÜ YMT – Kulüp Yönetim ve Operasyon Platformu

## 1. Projenin amacı

Sakarya Üniversitesi Yazılım Mühendisliği Topluluğu (SAÜ YMT) için kapsamlı, modüler, güvenli, sürdürülebilir ve ölçeklenebilir bir kulüp yönetim platformu geliştir.

Platformun amacı; kulübün komitelerini, etkinliklerini, sponsorluk süreçlerini, yarışma hazırlıklarını, görevlerini, finansal süreçlerini ve üyelerini tek bir merkezi sistem üzerinden yönetmektir.

Sistem yalnızca veri kaydedilen bir yönetim paneli değil, komitelerin birbirleriyle koordineli çalışabileceği bir operasyon platformu olmalıdır.

## 2. Teknoloji yığını

Aşağıdaki teknolojileri kullan:

- .NET 10 LTS
- ASP.NET Core MVC
- C#
- Entity Framework Core
- PostgreSQL
- ASP.NET Core Identity
- Razor Views
- Bootstrap 5
- FullCalendar
- SignalR
- Docker ve Docker Compose
- xUnit
- Git ve GitHub Actions

Klasik .NET Framework kullanma. Modern .NET altyapısını tercih et.

Kullanılacak NuGet paketlerinin .NET 10 ile uyumluluğunu doğrula. Gereksiz bağımlılıklar ekleme.

## 3. Yazılım mimarisi

Modular Monolith ve Clean Architecture prensiplerini temel al.

Başlangıçta microservice mimarisi kullanma. Ancak modüllerin ileride bağımsız servislere dönüştürülebilmesini mümkün kılacak şekilde sınırlarını belirle.

Önerilen solution yapısı:

```text
SAUYMT/
├── src/
│   ├── SAUYMT.Domain/
│   ├── SAUYMT.Application/
│   ├── SAUYMT.Infrastructure/
│   └── SAUYMT.Web/
├── tests/
│   ├── SAUYMT.UnitTests/
│   └── SAUYMT.IntegrationTests/
├── docs/
├── docker-compose.yml
├── .env.example
├── .gitignore
├── README.md
└── SAUYMT.sln
```

Modülleri ilgili katmanlarda feature-based klasör yapısıyla organize et.

Temel prensipler:

- SOLID
- Separation of Concerns
- Dependency Injection
- Asenkron veritabanı işlemleri
- Güçlü tip kontrolü
- Merkezi hata yönetimi
- Structured logging
- Sunucu tarafında validation
- Tekrar kullanılabilir UI bileşenleri
- Modüller arası kontrollü iletişim
- Gereksiz abstraction ve overengineering yapılmaması

Entity Framework Core zaten repository ve unit of work davranışı sağladığı için gereksiz Generic Repository katmanı oluşturma.

## 4. Kullanıcı yönetimi ve yetkilendirme

ASP.NET Core Identity kullanarak güvenli bir kimlik doğrulama sistemi oluştur.

Başlangıç rolleri:

- SuperAdmin
- President
- VicePresident
- CommitteeLeader
- Member

Rollerin yanında komite bazlı yetkilendirme de bulunmalıdır.

Komite başkanları sadece kendi komitelerinin operasyonlarını yönetebilmelidir. Yönetim kurulu yetkileri yapılandırılabilir olmalıdır.

Bir kullanıcı birden fazla komiteye üye olabilmelidir.

Kullanıcı bilgileri:

- Ad
- Soyad
- E-posta
- Telefon
- Profil fotoğrafı
- Öğrenci numarası
- Bölüm
- Sınıf
- Komite üyelikleri
- Kulüp içerisindeki görevi
- Üyelik başlangıç tarihi
- Aktif/pasif durumu

Herkese açık kayıt sistemi yerine davet veya yönetici tarafından kullanıcı oluşturma mekanizmasını temel al.

Yetkilendirme yalnızca frontend üzerinden değil, backend seviyesinde policy ve resource-based authorization kullanılarak uygulanmalıdır.

## 5. Akademik dönem ve yönetim devri

Kulüp yönetiminin yıllar içerisinde değişeceğini göz önünde bulundur.

Akademik dönem veya faaliyet yılı yönetimi oluştur.

Örnek:

- 2026–2027
- 2027–2028
- 2028–2029

Her dönemin etkinlikleri, görevleri, komite üyelikleri, yönetim kadrosu ve raporları takip edilebilmelidir.

Geçmiş yılların verileri silinmeden arşivlenebilmelidir.

Yeni yönetime görev ve yetki devri yapılabilmelidir.

## 6. Ana kontrol paneli – Dashboard

Modern ve profesyonel bir dashboard oluştur.

Dashboard kullanıcının rolüne ve yetkilerine göre dinamik veri göstermelidir.

Gösterilecek bilgiler:

- Yaklaşan etkinlikler
- Aktif etkinlik sayısı
- Bekleyen görevler
- Gecikmiş görevler
- Aktif sponsorluk görüşmeleri
- Yaklaşan yarışmalar
- Bekleyen SKS işlemleri
- Yönetim onayı bekleyen talepler
- Son aktiviteler
- Komitelerin iş yükü
- Kişisel görevlerim
- Duyurular
- Hızlı işlem butonları

Ana sayfada kulübün ortak takvimi bulunmalıdır.

Takvimde etkinlikler, toplantılar, yarışmalar, görev teslim tarihleri, medya paylaşımları ve sponsorluk görüşmeleri farklı renklerle görüntülenebilmelidir.

Aylık, haftalık ve günlük takvim görünümleri desteklenmelidir.

## 7. Komite yönetimi

Komiteler kod içerisine sabit olarak tanımlanmamalıdır.

Yönetim panelinden yeni komite oluşturulabilmeli, komite ismi değiştirilebilmeli ve üyeler atanabilmelidir.

Başlangıç komiteleri:

- Etkinlik Birimi
- Sponsorluk Birimi
- Yarışma Hazırlık Birimi
- Medya ve Tasarım Birimi

Ayrıca yönetim kuruluna özel alanlar bulunmalıdır.

Her komitenin kendi dashboard'u, görevleri, üyeleri, sorumluları ve ilgili işlemleri bulunmalıdır.

## 8. Etkinlik yönetimi modülü

Etkinlik birimi yeni etkinlik oluşturabilmeli ve tüm hazırlık süreçlerini takip edebilmelidir.

Etkinlik alanları:

- Etkinlik adı
- Açıklama
- Etkinlik türü
- Planlanan başlangıç ve bitiş zamanı
- Alternatif tarih
- Konum
- Çevrim içi etkinlik bağlantısı
- Etkinlik sorumlusu
- Görevli üyeler
- Hedef katılımcı kitlesi
- Tahmini katılımcı sayısı
- Gerçekleşen katılımcı sayısı
- Tahmini bütçe
- Gerçekleşen bütçe
- Konuk ihtiyacı
- Sponsor ihtiyacı
- SKS başvuru gerekliliği
- Ekipman ihtiyaçları
- Etkinlik belgeleri
- Katılım formu bağlantısı
- Görsel ve medya dosyaları
- Etkinlik sonrası değerlendirme

Etkinlik durumları:

- Fikir aşamasında
- Planlanıyor
- Onay bekliyor
- Hazırlanıyor
- Hazır
- Tamamlandı
- Ertelendi
- İptal edildi

Etkinliğe özel dinamik checklist sistemi oluştur.

Varsayılan checklist maddeleri:

- Konuk araştırması tamamlandı.
- Konuk ile iletişime geçildi.
- Konuk katılımı onaylandı.
- Sponsor bulundu.
- SKS başvurusu yapıldı.
- SKS onayı alındı.
- Salon rezervasyonu yapıldı.
- Afiş hazırlandı.
- Sosyal medya duyurusu yapıldı.
- Katılım formu oluşturuldu.
- Teknik hazırlıklar tamamlandı.
- Sertifikalar hazırlandı.
- Etkinlik gerçekleştirildi.
- Etkinlik sonrası rapor hazırlandı.

Her checklist maddesinde:

- Sorumlu kişi
- Durum
- Son teslim tarihi
- Açıklama
- Zorunlu/isteğe bağlı bilgisi
- Uygulanamaz seçeneği
- Tamamlanma tarihi

bulunmalıdır.

Etkinliğin hazırlık yüzdesi uygulanabilir checklist maddeleri üzerinden otomatik hesaplanmalıdır.

Tekrarlanan etkinlikler için checklist şablonları oluşturulabilmelidir.

## 9. Sponsorluk modülü

CRM mantığında çalışan bir sponsorluk yönetim sistemi tasarla.

Firma bilgileri:

- Firma adı
- Sektör
- Web sitesi
- İletişim bilgileri
- Yetkili kişi veya kişiler
- Firma hakkında notlar
- Firmadan sorumlu kulüp üyesi
- Geçmiş sponsorluklar

Sponsorluk görüşmesi bilgileri:

- İlgili firma
- İlgili etkinlik veya etkinlikler
- Sorumlu üye
- Sponsorluk türü
- Firmadan beklentilerimiz
- Firmaya sunacağımız avantajlar
- Talep edilen maddi destek
- Anlaşılan maddi destek
- Ayni destek
- Para birimi
- Son görüşme tarihi
- Bir sonraki iletişim tarihi
- Görüşme notları
- Teklif ve sözleşme belgeleri

Sponsorluk durumları:

- Araştırılıyor
- İletişime geçilecek
- İletişime geçildi
- Görüşülüyor
- Teklif gönderildi
- Yanıt bekleniyor
- Anlaşma sağlandı
- Destek teslim edildi
- Olumsuz sonuçlandı
- Görüşme sonlandırıldı

Liste ve Kanban görünümleri oluştur.

Firma kaydı ile sponsorluk görüşmesini ayrı entity olarak modelle. Bir firma farklı etkinliklere veya dönemlere birden fazla kez sponsor olabilmelidir.

## 10. Yarışma hazırlık modülü

Yarışma Hazırlık Birimi araştırdığı yarışmaları sisteme ekleyebilmelidir.

Yarışma bilgileri:

- Yarışma adı
- Organizatör
- Kategori
- Açıklama
- Resmî web sitesi
- Başvuru bağlantısı
- Başvuru başlangıç tarihi
- Son başvuru tarihi
- Yarışma tarihi
- Konum
- Katılım şartları
- Takım büyüklüğü
- Ödüller
- Gerekli teknolojiler
- İlgili dokümanlar
- Sorumlu kişi
- Araştırma notları

Bir yarışmaya birden fazla kulüp takımı katılabilmelidir.

Takım bilgileri:

- Takım adı
- Takım kaptanı
- Takım üyeleri
- Proje adı
- Proje açıklaması
- GitHub repository bağlantısı
- Başvuru durumu
- Geliştirme ilerlemesi
- Başvuru belgeleri
- Yarışma sonucu

Başvuru tarihi yaklaşan yarışmalar için otomatik bildirim oluştur.

## 11. Medya ve tasarım modülü

Medya ve Tasarım Birimi için içerik ve tasarım yönetimi oluştur.

Özellikler:

- Etkinlik afişi talepleri
- Sosyal medya içerik talepleri
- İçerik paylaşım takvimi
- Tasarım görevleri
- İçerik sorumlusu
- Tasarım dosyaları ve revizyonlar
- Açıklama metinleri
- Paylaşım platformları
- Yönetim onay süreçleri

İçerik durumları:

- Talep oluşturuldu
- Tasarlanıyor
- Onay bekliyor
- Revizyon gerekli
- Onaylandı
- Paylaşım planlandı
- Paylaşıldı

## 12. Ortak görev yönetimi

Tüm komitelerin kullanabileceği merkezi bir görev yönetim sistemi oluştur.

Görevler bir komiteye, etkinliğe, yarışmaya, sponsorluk görüşmesine, medya talebine veya toplantı kararına bağlanabilmelidir.

Görev alanları:

- Başlık
- Açıklama
- Görevi oluşturan kullanıcı
- Sorumlu kullanıcılar
- İlgili komite
- İlgili kayıt
- Öncelik
- Başlangıç tarihi
- Son teslim tarihi
- Tamamlanma tarihi
- Alt görevler
- Yorumlar
- Dosya ekleri

Görev durumları:

- Yapılacak
- Devam ediyor
- İnceleniyor
- Engellenmiş
- Tamamlandı
- İptal edildi

Öncelikler:

- Düşük
- Normal
- Yüksek
- Kritik

Kanban, liste ve kişisel görevler görünümleri oluştur.

Gecikmiş görevleri otomatik tespit et. Görev durum değişikliklerini kaydet.

## 13. Konuk ve konuşmacı havuzu

Kulübün mevcut ve geçmiş konuşmacılarını takip edebilmesi için merkezi bir konuk havuzu oluştur.

Bilgiler:

- Ad soyad
- Kurum
- Pozisyon
- Uzmanlık alanları
- E-posta
- Telefon
- LinkedIn bağlantısı
- Geçmiş etkinlikler
- İletişim geçmişi
- İletişimden sorumlu kulüp üyesi
- Notlar

Konuklar birden fazla etkinliğe bağlanabilmelidir.

Kişisel iletişim bilgileri yalnızca yetkili kullanıcılar tarafından görüntülenebilmelidir.

## 14. SKS süreçleri

Sağlık, Kültür ve Spor Daire Başkanlığı ile ilgili kulüp işlemleri için ayrı takip alanı oluştur.

- Etkinlik başvuruları
- Gerekli belgeler
- Başvuru sorumlusu
- Başvuru tarihi
- Son teslim tarihi
- Başvuru durumu
- Onay tarihi
- Revizyon talepleri
- İlgili etkinlik
- Açıklamalar

Bu modül üniversitenin resmî sistemine otomatik başvuru yaptığını iddia etmemelidir. Başlangıçta yalnızca kurum içi süreç takibi sağlanmalıdır.

## 15. Finans ve bütçe yönetimi

Kulübün finansal hareketlerinin yönetilmesini sağla.

Özellikler:

- Gelir kayıtları
- Gider kayıtları
- Etkinlik bütçeleri
- Sponsor gelirleri
- Ayni sponsorluk kayıtları
- Tahmini ve gerçekleşen bütçe karşılaştırması
- Ödeme durumu
- Makbuz ve fatura ekleri
- Harcama onayları
- Dönemlik finans raporları

Finansal değerler için decimal veri tipi ve uygun precision kullan.

Ayni sponsorlukları nakit gelir ile karıştırma.

Finansal kayıtlar yalnızca ilgili yetkiye sahip kullanıcılar tarafından görüntülenebilmeli veya değiştirilebilmelidir.

## 16. Toplantı ve karar yönetimi

- Toplantı başlığı
- Toplantı tarihi
- İlgili komiteler
- Katılımcılar
- Gündem maddeleri
- Toplantı notları
- Alınan kararlar
- Karar sorumluları
- Kararlardan oluşturulan görevler
- İlgili belgeler

Toplantıda alınan bir karardan doğrudan görev oluşturulabilmelidir.

## 17. Komiteler arası entegrasyon

Bu bölüm sistemin en önemli özelliklerinden biridir.

Örnek iş akışları:

### Sponsor talebi

Etkinlik birimi bir etkinlik için sponsor ihtiyacı belirttiğinde:

1. İlgili etkinlikle bağlantılı sponsorluk talebi oluştur.
2. Sponsorluk birimine bildirim gönder.
3. Sponsorluk birimi talebi üstlenebilsin.
4. Görüşme sonucu etkinlik detayına yansısın.
5. Sponsor durumu etkinliğin hazırlık checklist'i ile senkronize edilsin.

### Medya talebi

Etkinlik için afiş veya sosyal medya paylaşımı gerektiğinde:

1. Medya birimine talep oluştur.
2. Etkinlik bilgilerini ilgili talebe bağla.
3. Medya birimi sorumlu kişi atayabilsin.
4. Tasarım tamamlandığında etkinlik birimine bildirim gönder.
5. Onay ve paylaşım durumları etkinlik ekranında görüntülensin.

### SKS talebi

Etkinlik SKS onayı gerektiriyorsa ilgili başvuru sürecini oluştur ve yönetim kuruluna bildir.

### Toplantı kararı

Toplantıda alınan bir karar, ilgili komitenin görev listesine dönüştürülebilsin.

Modüller arasında tutarlı veri güncellemeleri sağla. Aynı bilginin farklı tablolarda gereksiz ve kontrolsüz şekilde tekrar edilmesinden kaçın.

İş akışlarında yinelenen talep oluşmasını engelle.

## 18. Bildirim sistemi

Uygulama içi bildirim merkezi oluştur.

Bildirim türleri:

- Yeni görev ataması
- Yaklaşan görev teslim tarihi
- Geciken görev
- Yeni sponsor talebi
- Sponsorluk durumu değişikliği
- Yeni medya talebi
- Etkinlik tarihi yaklaşması
- Yarışma başvuru tarihinin yaklaşması
- SKS işlemleri
- Yönetim duyuruları
- Onay talepleri

Okundu/okunmadı durumu desteklenmelidir.

SignalR ile anlık bildirim altyapısı oluştur.

Zamanlanmış bildirimler için tekrar eden bildirim üretimini engelleyen, test edilebilir background service altyapısı tasarla.

E-posta bildirimleri ileride eklenebilecek şekilde altyapıyı genişletilebilir tut.

## 19. Doküman ve dosya yönetimi

Etkinlikler, finans kayıtları, sponsorluklar, toplantılar ve diğer modüllerle ilişkili dosyalar yüklenebilmelidir.

- Dosya adı
- Dosya türü
- Dosya boyutu
- Yükleyen kişi
- Yüklenme tarihi
- İlgili kayıt
- Erişim yetkisi

Dosya saklama için IFileStorage benzeri bir abstraction oluştur.

Geliştirme ortamında güvenli yerel depolama kullan. Gelecekte S3 veya Azure Blob Storage entegrasyonu yapılabilsin.

Dosyaları doğrudan public web root içerisinde saklama.

Dosya boyutu, uzantısı, içerik türü ve erişim yetkilerini kontrol et.

## 20. Raporlama ve arşiv

Aşağıdaki raporlar için altyapı oluştur:

- Dönemlik etkinlik raporu
- Komite faaliyet raporu
- Sponsorluk raporu
- Yarışma katılım raporu
- Görev tamamlanma istatistikleri
- Finansal durum raporu
- Etkinlik katılım istatistikleri

Filtreleme ve geçmiş akademik dönemlere göre sorgulama desteklenmelidir.

PDF ve Excel dışa aktarma özellikleri sonraki geliştirme aşamalarında eklenebilecek şekilde planlanmalıdır.

## 21. Veritabanı tasarımı

Entity Framework Core Code First yaklaşımını kullan.

Aşağıdaki entity'leri değerlendir ve ilişkilerini ihtiyaçlara göre oluştur:

```text
ApplicationUser
ApplicationRole
AcademicTerm
Committee
CommitteeMembership
Event
EventParticipant
EventChecklistItem
ChecklistTemplate
ChecklistTemplateItem
Guest
EventGuest
Company
CompanyContact
SponsorshipRequest
SponsorshipDeal
SponsorshipInteraction
Competition
CompetitionTeam
CompetitionTeamMember
MediaRequest
MediaContent
WorkItem
WorkItemAssignment
WorkItemComment
SksApplication
FinancialTransaction
Budget
Meeting
MeetingParticipant
MeetingDecision
Notification
Announcement
Document
AuditLog
```

Bu entity listesi başlangıç önerisidir. Gereksinimlere uygun şekilde düzenle ve değişiklikleri dokümante et.

Önemli kurallar:

- İlişkisel bütünlüğü koru.
- Uygun foreign key ve unique constraint tanımla.
- Sorgulara uygun index oluştur.
- Gerektiğinde optimistic concurrency uygula.
- Tarihleri UTC olarak sakla.
- Arayüzde Europe/Istanbul saat dilimini kullan.
- Finansal verilerde float/double kullanma.
- Uygun alanlarda CreatedAt, UpdatedAt, CreatedBy ve UpdatedBy bilgilerini tut.
- Arşivleme ihtiyacı olan kayıtlar için kontrollü soft delete uygula.
- Kritik kayıtların yanlışlıkla cascade delete ile silinmesini önle.
- Görev ve belge ilişkilerinde referans bütünlüğünü koruyan bir model kullan.

ER diyagramını Mermaid formatında docs/database-design.md içerisinde oluştur.

## 22. Güvenlik

Aşağıdaki güvenlik önlemlerini uygula:

- ASP.NET Core Identity
- Güvenli parola politikası
- Güvenli cookie ayarları
- CSRF koruması
- XSS koruması
- SQL injection koruması
- Sunucu tarafı validation
- Resource-based authorization
- Yetkisiz kaynak erişiminin engellenmesi
- Giriş denemesi sınırlandırması
- Güvenli dosya yükleme
- Hassas verilerin loglanmaması
- Güvenli secret yönetimi
- Kritik işlemler için audit log
- Production ortamında HTTPS

Gerçek kullanıcı verileri, kişisel iletişim bilgileri ve finansal kayıtlar için yetkisiz erişimi engelle.

Parola, connection string veya API key gibi gizli bilgileri repository'ye ekleme.

## 23. Frontend ve UI/UX tasarımı

Profesyonel, modern ve kurumsal görünümlü bir yönetim paneli oluştur.

Tasarım:

- Sol sidebar
- Üst navigasyon
- Bildirim merkezi
- Kullanıcı profil menüsü
- Responsive tasarım
- Türkçe arayüz
- Açık ve koyu tema
- Kart tabanlı dashboard
- Durumları gösteren renkli etiketler
- Kanban panoları
- Filtrelenebilir tablolar
- Arama alanları
- Pagination
- Erişilebilir formlar
- Boş veri durumları
- Yüklenme durumları
- Başarı ve hata mesajları

Sidebar menüleri:

```text
Ana Sayfa
Takvim
Görevlerim
Komiteler
Etkinlik Yönetimi
Sponsorluk Yönetimi
Yarışma Hazırlık
Medya ve Tasarım
Konuk Havuzu
SKS İşlemleri
Finans ve Bütçe
Toplantılar
Dokümanlar
Duyurular
Raporlar
Kullanıcı Yönetimi
Ayarlar
```

Kullanıcının erişim yetkisi olmayan menüleri gösterme.

Arayüzün Türkçe, kodun ve teknik dokümantasyonun İngilizce olmasını tercih et.

SAÜ YMT logosu mevcut değilse geçici, sade bir metin tabanlı logo kullan. Gerçek logo daha sonra değiştirilebilsin.

## 24. Test stratejisi

Unit test ve integration test altyapısını kur.

Öncelikli testler:

- Kimlik doğrulama
- Rol ve komite yetkilendirmesi
- Komiteler arası yetkisiz erişim
- Etkinlik oluşturma
- Checklist ilerleme hesaplaması
- Görev atama
- Sponsorluk talebi oluşturma
- Medya talebi oluşturma
- Aynı talebin tekrar oluşmasının engellenmesi
- Bildirim oluşturma
- Finansal erişim kontrolü
- Tarih ve saat dilimi işlemleri
- Veritabanı ilişkileri
- Dosya erişim yetkileri

GitHub Actions ile restore, build ve test işlemlerini çalıştıran CI workflow oluştur.

## 25. Docker ve geliştirme ortamı

Docker Compose ile PostgreSQL ve web uygulamasının çalışabileceği bir geliştirme ortamı oluştur.

- PostgreSQL için persistent volume
- Health check
- Ortam değişkenleri
- .env.example
- Geliştirme ve production ayarlarının ayrılması
- Güvenli veritabanı migration stratejisi

Uygulamanın Docker olmadan yerel .NET SDK ile de çalıştırılabilmesini sağla.

Windows, Visual Studio, VS Code ve Linux/WSL ortamlarında kurulum adımlarını README içerisinde açıkla.

## 26. Başlangıç geliştirme kapsamı – Phase 1

Bu görevde bütün modülleri yüzeysel ve hatalı biçimde tek seferde tamamlamaya çalışma.

Öncelikle sağlam bir proje temeli oluştur.

Phase 1 kapsamında aşağıdakileri gerçekten çalışır durumda teslim et:

1. Mevcut çalışma dizinini ve geliştirme ortamını incele.
2. Varsa AGENTS.md talimatlarını oku.
3. Solution ve katmanlı proje yapısını oluştur.
4. Projeler arasındaki dependency ilişkilerini yapılandır.
5. PostgreSQL ve EF Core bağlantısını kur.
6. ASP.NET Core Identity entegrasyonunu tamamla.
7. Login ve logout ekranlarını oluştur.
8. Rol ve komite bazlı yetkilendirmeyi kur.
9. Akademik dönem yönetiminin temelini oluştur.
10. Kullanıcı ve komite yönetiminin temel CRUD işlemlerini tamamla.
11. Etkinlik yönetiminin temel CRUD işlemlerini tamamla.
12. Etkinlik checklist sistemini çalışır hale getir.
13. Temel görev oluşturma ve atama işlemlerini tamamla.
14. Gerçek veritabanı verilerini kullanan dashboard oluştur.
15. Ortak takvimin temelini oluştur.
16. Sidebar ve genel sayfa layout'unu tamamla.
17. Diğer modüller için domain sınırlarını ve geliştirme planlarını tanımla.
18. İlk migration dosyalarını oluştur.
19. Development ortamı için örnek seed data oluştur.
20. Docker yapılandırmasını tamamla.
21. Kritik iş akışları için testleri yaz ve çalıştır.
22. Dokümantasyonu tamamla.

Henüz tamamlanmamış modülleri çalışıyormuş gibi gösterme.

Bu modülleri ileride geliştirilecek şekilde gerçekçi bir roadmap ile belirt.

Development için örnek kullanıcılar oluşturabilirsin ancak production ortamında varsayılan yönetici parolası kullanma. Yönetici hesabının ilk kurulumunda environment variable veya güvenli kurulum yaklaşımı kullan.

## 27. Dokümantasyon

Aşağıdaki dosyaları oluştur:

```text
README.md
AGENTS.md
docs/architecture.md
docs/database-design.md
docs/authorization-matrix.md
docs/business-rules.md
docs/module-workflows.md
docs/development-roadmap.md
docs/development-setup.md
docs/decisions/
```

Dokümantasyonda mimari kararları, modüllerin sorumluluklarını, veritabanı ilişkilerini, kullanıcı yetkilerini ve geliştirme adımlarını açıkla.

Geliştirme roadmap'ini aşamalara ayır:

- Phase 1: Foundation and Core Operations
- Phase 2: Sponsorship and Cross-Committee Workflows
- Phase 3: Competition and Media Management
- Phase 4: SKS, Finance and Meetings
- Phase 5: Notifications, Reporting and Archiving
- Phase 6: Security Hardening, Testing and Production Deployment

## 28. Çalışma kuralları

- Önce mevcut repository durumunu incele.
- Çalışan mevcut dosyaları gereksiz yere silme veya değiştirme.
- Projeyi küçük ve doğrulanabilir adımlarla geliştir.
- Büyük mimari kararları dokümante et.
- Gerektiğinde bağımlılık uyumluluklarını kontrol et.
- Kullanıcı tarafından talep edilmeyen uzak repository işlemlerini yapma.
- Benim onayım olmadan GitHub'a push yapma.
- Çalıştırmadığın testlerin başarılı olduğunu iddia etme.
- Gerçek veritabanı bağlantısı doğrulanamadıysa açıkça belirt.
- Placeholder veriler ile gerçek verileri birbirinden ayır.
- Build hatalarını çözmeden aşamayı tamamlanmış kabul etme.
- Eksik modülleri ve teknik borçları açıkça listele.
- Kritik bir belirsizlik yoksa makul teknik kararlar alarak doğrudan uygulamaya geç.

## 29. Teslim ve doğrulama

Geliştirme sonunda mümkün olan ortamda aşağıdaki işlemleri çalıştır:

```bash
dotnet --info
dotnet restore
dotnet build
dotnet test
docker compose config
```

Ortam destekliyorsa PostgreSQL bağlantısını, migration işlemlerini, web uygulamasının açılmasını ve temel sayfaların çalışmasını doğrula.

Sonuç raporunda şunları belirt:

- Oluşturulan proje yapısı
- Tamamlanan özellikler
- Veritabanı modeli
- Alınan mimari kararlar
- Çalıştırılan komutlar
- Test sonuçları
- Uygulamayı yerelde başlatma adımları
- Tamamlanmamış özellikler
- Bilinen problemler
- Bir sonraki geliştirme aşaması

Şimdi mevcut çalışma ortamını inceleyerek kısa bir uygulama planı çıkar ve ardından Phase 1 geliştirmesine başla. Sadece plan veya örnek kod üretmekle kalma; gerekli proje ve kaynak dosyalarını gerçekten oluştur.