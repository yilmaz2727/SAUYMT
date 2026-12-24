# SAÜ YMT — Phase 2: Sponsorship Management & Cross-Committee Workflows

## 1. Amaç ve mevcut durum

SAÜ YMT kulüp yönetim platformunun Phase 1 aşaması tamamlandı.

Mevcut sistemde:

- ASP.NET Core ve .NET 10
- PostgreSQL ve Entity Framework Core
- ASP.NET Core Identity
- Rol ve komite bazlı yetkilendirme
- Kullanıcı, komite ve akademik dönem yönetimi
- Etkinlik yönetimi ve checklist
- Görev yönetimi
- Dashboard ve takvim
- Bildirim sistemi
- Belge yükleme
- 37 başarılı test

bulunmaktadır.

Şimdi Phase 2 kapsamında kapsamlı sponsorluk yönetimi ve komiteler arası entegre iş akışlarını geliştir.

## 2. Geliştirmeye başlamadan önce

- AGENTS.md dosyasını oku.
- Mevcut solution yapısını ve kod tabanını incele.
- README.md ve docs altındaki mimari, veritabanı, yetkilendirme ve doğrulama belgelerini incele.
- Mevcut Git durumunu kontrol et.
- Phase 1 testlerini çalıştırarak başlangıç durumunu doğrula.
- Mevcut entity, service, controller, authorization ve UI bileşenlerini yeniden kullan.
- Phase 1 kapsamında çalışan özellikleri bozma.
- Mevcut veritabanını silme veya sıfırlama.
- Gereksiz mimari değişiklikler yapma.

Kısa bir uygulama planı oluştur ve ardından doğrudan geliştirmeye başla.

## 3. Sponsorluk birimine özel dashboard

Sponsorluk Birimi için ayrı bir operasyon dashboard'u oluştur.

Dashboard üzerinde:

- Toplam kayıtlı firma sayısı
- İletişime geçilecek firmalar
- Aktif görüşmeler
- Yanıt beklenen firmalar
- Anlaşma sağlanan firmalar
- Olumsuz sonuçlanan görüşmeler
- Bekleyen etkinlik sponsorluk talepleri
- Yaklaşan takip tarihleri
- Geciken görüşmeler
- Toplam talep edilen maddi destek
- Anlaşılan maddi destek
- Teslim alınan maddi destek
- Ayni destekler
- Sponsorluk biriminin aktif görevleri

gösterilmelidir.

Tüm istatistikler gerçek veritabanı kayıtlarından hesaplanmalıdır.

Akademik dönem, etkinlik, firma, sorumlu kişi ve tarih aralığına göre filtreleme sağla.

Farklı para birimlerini doğrudan toplayarak yanıltıcı finansal değerler gösterme.

## 4. Firma yönetimi

Merkezi bir firma havuzu oluştur.

Her firma için aşağıdaki alanlar bulunmalıdır:

- Firma adı
- Sektör
- Firma logosu (isteğe bağlı)
- Web sitesi
- Genel e-posta adresi
- Genel telefon numarası
- LinkedIn bağlantısı
- Şehir
- Adres
- Firma açıklaması
- Potansiyel sponsorluk alanları
- Firmaya ilişkin notlar
- Firmadan sorumlu kulüp üyeleri
- Son iletişim tarihi
- Aktif/pasif durumu
- Oluşturan kullanıcı
- Oluşturulma ve güncellenme zamanı

Firma kayıtları için oluşturma, görüntüleme, düzenleme, arşivleme, arama ve filtreleme özellikleri geliştir.

Bir firmanın geçmiş sponsorluk ve görüşme kayıtlarını koru.

Firma kaydına akademik dönemden bağımsız erişilebilsin; ancak sponsorluk görüşmeleri ilgili akademik dönemle ilişkili olsun.

Benzer firma kayıtlarının yanlışlıkla tekrar oluşturulmasını önlemek için uygun doğrulama ve kullanıcı uyarıları ekle.

## 5. Firma yetkilileri

Bir firmada birden fazla iletişim kişisi bulunabilmelidir.

Her iletişim kişisi için:

- Ad soyad
- Departman
- Pozisyon
- E-posta
- Telefon
- LinkedIn bağlantısı
- Tercih edilen iletişim yöntemi
- Birincil iletişim kişisi bilgisi
- İletişim notları
- Aktif/pasif durumu

alanlarını oluştur.

Firma detay sayfasında ilgili kişileri listele.

Kişisel iletişim bilgilerini yalnızca yetkili kullanıcılara göster.

## 6. Sponsorluk talepleri

Etkinlik birimi veya yetkili yönetim üyeleri belirli bir etkinlik için sponsorluk talebi oluşturabilmelidir.

Talep alanları:

- Talep başlığı
- İlgili etkinlik
- Talebi oluşturan kullanıcı
- Talebi oluşturan komite
- Talep açıklaması
- İhtiyaç duyulan destek türleri
- Hedef maddi destek
- Para birimi
- İhtiyaç duyulan ürün veya hizmetler
- Tahmini miktar
- Son teslim tarihi
- Öncelik
- Sponsora sunulabilecek avantajlar
- Sponsorluk birimindeki sorumlu kişiler
- İlgili dosyalar
- Talep durumu

Talep durumları:

- Yeni talep
- İnceleniyor
- Sorumlu atandı
- Firma araştırılıyor
- Görüşmeler devam ediyor
- Kısmen karşılandı
- Karşılandı
- İptal edildi

Bir etkinlik için birden fazla sponsorluk talebi oluşturulabilsin.

Örneğin bir teknoloji zirvesinde:

- Yemek sponsoru
- Ulaşım sponsoru
- Ödül sponsoru
- Ana sponsor

ayrı sponsorluk talepleri olarak takip edilebilmelidir.

Bir talebin birden fazla firma tarafından karşılanabilmesini destekle.

## 7. Sponsorluk görüşmeleri — CRM

Firma kaydı, sponsorluk talebi ve sponsorluk görüşmesini ayrı domain kavramları olarak modelle.

Bir firma farklı etkinlikler ve akademik dönemler için birden fazla sponsorluk görüşmesine sahip olabilmelidir.

Her sponsorluk görüşmesinde:

- İlgili firma
- İlgili firma yetkilisi
- Görüşme başlığı
- İlgili akademik dönem
- İlgili etkinlikler
- İlgili sponsorluk talepleri
- Görüşmeden sorumlu üyeler
- Sponsorluk türü
- Firmadan beklentilerimiz
- Firmaya sunduğumuz avantajlar
- Talep edilen maddi destek
- Teklif edilen maddi destek
- Anlaşılan maddi destek
- Para birimi
- Talep edilen ayni destek
- Teklif edilen ayni destek
- Anlaşmaya varılan ayni destek
- Son iletişim tarihi
- Bir sonraki iletişim tarihi
- Tahmini sonuçlanma tarihi
- Görüşme önceliği
- Görüşme notları
- İlgili belgeler
- Görüşme durumu

bulunmalıdır.

Görüşme durumları:

1. Araştırılıyor
2. İletişime geçilecek
3. İletişime geçildi
4. Görüşülüyor
5. Teklif hazırlanıyor
6. Teklif gönderildi
7. Yanıt bekleniyor
8. Anlaşma sağlandı
9. Olumsuz sonuçlandı
10. Görüşme sonlandırıldı

Durum geçişlerinin iş kurallarını backend seviyesinde uygula.

Olumsuz sonuçlanan görüşmelerde olumsuz sonuçlanma nedeni kaydedilebilmelidir.

Tüm önemli durum değişiklikleri tarih, kullanıcı ve açıklama bilgileriyle izlenebilmelidir.

## 8. Sponsorluk Kanban panosu

Sponsorluk görüşmelerinin görsel olarak takip edilebileceği bir Kanban panosu oluştur.

Her kartta:

- Firma adı
- Görüşme başlığı
- İlgili etkinlik
- Sorumlu üye
- Talep edilen destek
- Son iletişim tarihi
- Bir sonraki görüşme tarihi
- Öncelik
- Gecikme bilgisi

görüntülensin.

Kanban özellikleri:

- Sürükle bırak ile durum değiştirme
- Firma ve etkinlik filtreleri
- Kullanıcıya göre filtreleme
- Akademik dönem filtresi
- Tarih filtreleri
- Karttan görüşme detayına geçiş
- Geciken görüşmelerin vurgulanması
- Durum başına kayıt sayısı

Sürükle bırak işlemlerinde yetkilendirme ve durum geçişi kuralları sunucu tarafında kontrol edilmelidir.

Başarısız işlemlerde kart önceki konumuna dönmeli ve kullanıcıya anlaşılır hata mesajı gösterilmelidir.

Kanban görünümüne alternatif olarak filtrelenebilir tablo görünümü oluştur.

## 9. İletişim geçmişi

Her sponsorluk görüşmesi için kronolojik bir iletişim geçmişi oluştur.

İletişim türleri:

- E-posta
- Telefon
- LinkedIn
- Yüz yüze görüşme
- Çevrim içi toplantı
- WhatsApp
- Diğer

Her iletişim kaydında:

- İletişim tarihi
- İletişimi gerçekleştiren kulüp üyesi
- Firma yetkilisi
- İletişim yöntemi
- Görüşme özeti
- Firma yanıtı
- Alınan kararlar
- Bir sonraki aksiyon
- Bir sonraki iletişim tarihi
- İlgili belgeler

alanları bulunmalıdır.

İletişim geçmişi görüşme detay sayfasında timeline şeklinde görüntülenmelidir.

Yeni iletişim kaydı oluşturulduğunda son iletişim tarihi otomatik güncellenmelidir.

Sistem başlangıçta e-posta veya WhatsApp mesajlarını otomatik göndermek zorunda değildir. Gerçek bir entegrasyon yoksa böyle bir özellik varmış gibi gösterme.

## 10. Sponsorluk anlaşmaları ve destek teslimi

Anlaşma sağlanması ile desteğin gerçekten teslim alınmasını birbirinden ayır.

Sponsorluk anlaşması bilgileri:

- İlgili firma
- İlgili görüşme
- İlgili etkinlikler
- Karşılanan sponsorluk talepleri
- Anlaşma tarihi
- Kararlaştırılan destekler
- Ödeme veya teslim tarihi
- Gerçekleşen ödeme veya teslim bilgileri
- Sponsora karşı yükümlülükler
- Anlaşma belgeleri
- İlgili sorumlu kişiler
- Anlaşma durumu

Destek türleri:

- Maddi destek
- Ürün desteği
- Hizmet desteği
- Yemek ve içecek desteği
- Ulaşım desteği
- Konaklama desteği
- Eğitim veya lisans desteği
- Ödül desteği
- Mekân desteği
- Diğer

Bir anlaşmada birden fazla destek kalemi bulunabilmelidir.

Her destek kalemi için:

- Destek türü
- Açıklama
- Taahhüt edilen miktar
- Teslim alınan miktar
- Birim
- Maddi destek ise tutar ve para birimi
- Beklenen teslim tarihi
- Gerçek teslim tarihi
- Teslim durumu
- Teslim notu

alanlarını oluştur.

Anlaşma durumları:

- Onay bekliyor
- Onaylandı
- Teslim bekleniyor
- Kısmen teslim edildi
- Tamamen teslim edildi
- İptal edildi

Sponsorluk anlaşması oluşturmak otomatik olarak ödeme alındığı anlamına gelmemelidir.

İleride oluşturulacak finans modülüne uygun ilişkileri tasarla, ancak Phase 2 kapsamında bütün finans modülünü geliştirmeye çalışma.

## 11. Sponsora karşı yükümlülükler

Kulübün sponsora verdiği sözlerin de takibini sağla.

Örnek yükümlülükler:

- Afişte firma logosunun kullanılması
- Instagram paylaşımı
- LinkedIn paylaşımı
- Etkinlik sırasında firma tanıtımı
- Stant alanı sağlanması
- Firma temsilcisine konuşma süresi verilmesi
- Etkinlik sonrası rapor gönderilmesi
- Katılım istatistiklerinin paylaşılması

Her yükümlülük için:

- Açıklama
- Sorumlu komite
- Sorumlu kullanıcı
- Son teslim tarihi
- Durum
- İlgili görev
- Tamamlanma kanıtı veya belge

alanları bulunmalıdır.

Yükümlülükler mevcut ortak görev sistemiyle ilişkilendirilebilmelidir.

Medya modülü ileride geliştirileceği için bu aşamada mevcut görev sistemi üzerinden Medya ve Tasarım Birimine uygun görevler atanabilsin.

## 12. Etkinlik ve sponsorluk entegrasyonu

Bu bölüm Phase 2'nin temel gereksinimidir.

### Senaryo 1: Etkinlikten sponsorluk talebi

Etkinlik birimi bir etkinliğin detay sayfasında sponsor ihtiyacını belirttiğinde:

1. Kullanıcı sponsorluk ihtiyacının detaylarını girebilmeli.
2. İlgili etkinliğe bağlı sponsorluk talebi oluşturulmalı.
3. Talep sponsorluk biriminin dashboard'una yansımalı.
4. Yetkili sponsorluk üyelerine bildirim gönderilmeli.
5. Sponsorluk birimi talebe sorumlu kişiler atayabilmeli.
6. Bir veya birden fazla firma ile görüşme başlatılabilmeli.
7. Görüşmeler etkinlik sayfasında yetkiye uygun özet bilgilerle görüntülenebilmeli.

### Senaryo 2: Sponsor bulunması

Firma ile anlaşma sağlandığında:

- Anlaşma ilgili sponsorluk talebine bağlanmalı.
- Etkinlik sayfasına anlaşma durumu yansımalı.
- Etkinlik sorumlusuna bildirim gönderilmeli.
- Sponsor checklist maddesi iş kurallarına göre güncellenmeli.

Bir talebin kısmen karşılanması etkinliğin tüm sponsor ihtiyaçlarının karşılandığı anlamına gelmemelidir.

Sponsor checklist maddesi ancak etkinliğin zorunlu sponsorluk talepleri yeterli düzeyde karşılandığında tamamlanmalıdır.

Anlaşma sağlandı ve destek teslim alındı durumlarını ayrı göster.

### Senaryo 3: Sponsorluk ihtiyacı değişikliği

Etkinlik ertelenir, iptal edilir veya sponsor ihtiyacı değişirse:

- Sponsorluk birimine bildirim gönder.
- İlgili talepleri ve görüşmeleri yeni duruma göre işaretle.
- Mevcut anlaşmaları kontrolsüz biçimde otomatik iptal etme.
- Yetkili kullanıcı tarafından değerlendirilmesi gereken kayıtları belirt.
- Eski kayıtları ve görüşme geçmişini koru.

### Senaryo 4: Tekrarlanan işlemler

Kullanıcının butona birden fazla defa basması veya aynı isteğin tekrar gönderilmesi:

- Yinelenen otomatik sponsorluk talepleri
- Aynı bildirimden birden fazla oluşması
- Yinelenen görev atamaları
- Hatalı checklist güncellemeleri

oluşturmamalıdır.

Ancak kullanıcı tarafından bilinçli şekilde oluşturulan farklı sponsorluk ihtiyaçları desteklenmelidir.

Transaction, uygun unique constraint ve idempotency mekanizmalarını değerlendir.

## 13. Etkinlik detay sayfasının geliştirilmesi

Mevcut etkinlik detay sayfasına Sponsorluk sekmesi veya bölümü ekle.

Bu bölümde:

- Sponsor ihtiyacı
- Oluşturulan sponsorluk talepleri
- Taleplerin karşılanma durumu
- Sponsorluk sorumluları
- Görüşülen firma sayısı
- Anlaşma sağlanan firmalar
- Talep edilen destekler
- Sağlanan destekler
- Teslim edilen destekler
- Beklenen teslimler
- Sponsora karşı yükümlülükler

gösterilsin.

Etkinlik birimi kullanıcılarına yetkileri dahilinde gerekli operasyonel bilgileri göster. Hassas firma iletişim bilgilerini veya finansal detayları kontrolsüz biçimde paylaşma.

## 14. Görev yönetimi entegrasyonu

Mevcut görev modülünü kullan.

Sponsorluk görüşmesi veya talebi içerisinden görev oluşturulabilsin.

Örnek görevler:

- Firma araştırması yap.
- İnsan kaynakları departmanına ulaş.
- Sponsorluk teklif dosyasını hazırla.
- Firma ile yeniden iletişime geç.
- Anlaşma belgesini yükle.
- Sponsor ürünlerini teslim al.
- Sponsor logosunu medya birimine ilet.
- Sponsora etkinlik sonrası raporu gönder.

Görevler mevcut kişisel görevler ekranında görüntülenmelidir.

İlgili görev tamamlandığında sponsorluk detay ekranından durumu takip edilebilmelidir.

Aynı görev yönetimi özelliği için ikinci ve bağımsız bir sistem oluşturma.

## 15. Bildirim ve hatırlatma sistemi

Mevcut bildirim altyapısını genişlet.

Yeni bildirim türleri:

- Yeni sponsorluk talebi
- Sponsorluk sorumlusu ataması
- Yaklaşan firma görüşmesi
- Geciken firma görüşmesi
- Sponsorluk durum değişikliği
- Anlaşma onay talebi
- Anlaşma sağlanması
- Olumsuz sonuçlanan görüşme
- Yaklaşan destek teslim tarihi
- Geciken destek teslimi
- Sponsor yükümlülüğünün yaklaşması
- Etkinlik tarihinin değişmesi veya iptali

Zamanlanmış hatırlatmalar için mevcut background service altyapısını değerlendir.

Hatırlatmalar yapılandırılabilir olsun ve tekrar eden gereksiz bildirimlerin önüne geçilsin.

Bildirimlere tıklandığında ilgili detay sayfasına güvenli biçimde yönlendirme sağla.

## 16. Ortak takvim entegrasyonu

Mevcut kulüp takvimine şu kayıtları ekle:

- Firma görüşmeleri
- Takip iletişimi tarihleri
- Sponsorluk teklif teslim tarihleri
- Anlaşma tarihleri
- Beklenen ürün ve hizmet teslimleri
- Sponsorluk görevlerinin son teslim tarihleri
- Sponsora karşı yükümlülüklerin tarihleri

Sponsorluk kayıtları takvimde ayrı renkle gösterilsin.

Takvim kullanıcının erişim yetkilerine ve seçilen akademik döneme göre filtrelenmelidir.

## 17. Sponsorluk teklifleri ve dokümanlar

Mevcut belge yükleme altyapısını yeniden kullan.

İlgili dosyalar:

- Sponsorluk teklif paketleri
- Firma sunumları
- Sponsorluk anlaşmaları
- Görüşme belgeleri
- Firma logoları
- Teslim tutanakları
- Sponsorluk kanıtları

Dosyalar doğrudan herkese açık URL üzerinden erişilebilir olmamalıdır.

Belge indirme ve görüntüleme yetkilerini backend seviyesinde kontrol et.

Mevcut dosya yükleme güvenlik kurallarını koru.

## 18. Yetkilendirme matrisi

Mevcut rol ve komite bazlı yetkilendirme altyapısını genişlet.

### Yönetim ve yetkili yöneticiler

- Sponsorluk kayıtlarını yetkileri kapsamında görüntüleyebilme
- Sponsorluk anlaşmalarını onaylayabilme
- Komiteler arası talepleri takip edebilme
- Sponsorluk raporlarına erişebilme

### Sponsorluk Birimi Başkanı

- Firma kayıtlarını yönetme
- Sponsorluk görüşmeleri oluşturma ve düzenleme
- Üyelere görüşme ve görev atama
- Sponsorluk taleplerini yönetme
- Birim raporlarını görüntüleme
- Anlaşmaları yönetim onayına sunma

### Sponsorluk Birimi Üyesi

- Yetkisi dahilindeki firma kayıtlarını görüntüleme
- Atanmış görüşmeleri güncelleme
- İletişim geçmişi oluşturma
- Kendi görevlerini yönetme
- Yetkisi varsa yeni firma önerisi veya görüşme oluşturma

### Etkinlik Birimi Başkanı

- Kendi komitesine ait etkinliklerde sponsorluk talebi oluşturma
- Talepleri takip etme
- Etkinliğe bağlı sponsorluk durumunu görüntüleme

### Etkinlik Birimi Üyesi

- Yetkisi bulunan etkinliklerin sponsorluk özetlerini görüntüleme
- Kendine atanan görevleri takip etme

### Diğer komite üyeleri

- Yalnızca kendilerine atanmış veya erişim izni verilmiş ilgili görevleri görüntüleme

Komiteye özel yetkileri role göre sabit varsayımlarla değil, mevcut üyelik ve authorization yapısıyla uygula.

IDOR ve doğrudan URL üzerinden yetkisiz erişim senaryolarını engelle.

## 19. Veritabanı tasarımı

Mevcut entity ve ilişki yapılarını incele.

Aşağıdaki entity'leri ihtiyaçlara göre oluştur veya mevcut olanları genişlet:

```text
Company
CompanyContact
CompanyAssignment
SponsorshipRequest
SponsorshipRequestItem
SponsorshipOpportunity
SponsorshipOpportunityAssignment
SponsorshipOpportunityEvent
SponsorshipOpportunityRequest
SponsorshipInteraction
SponsorshipStatusHistory
SponsorshipAgreement
SponsorshipAgreementItem
SponsorshipAgreementAllocation
SponsorshipDelivery
SponsorObligation
```

Bu liste kesin değildir. Mevcut mimari ve iş ihtiyaçlarına göre daha basit ve tutarlı bir model oluştur.

Önemli kurallar:

- Bir firma farklı dönemlerde birden fazla görüşmeye sahip olabilir.
- Bir görüşme birden fazla etkinlikle ilişkili olabilir.
- Bir sponsorluk talebi birden fazla firma tarafından karşılanabilir.
- Bir anlaşma birden fazla destek kalemi içerebilir.
- Desteklerin etkinliklere ve taleplere dağıtımı izlenebilir olmalıdır.
- Aynı destek miktarını birden fazla etkinlikte tekrar sayma.
- Finansal tutarlar için decimal kullan.
- Para birimini açık sakla.
- Tarihleri UTC olarak sakla.
- Arayüzde Europe/Istanbul saat dilimini koru.
- Foreign key, index ve gerekli unique constraint'leri oluştur.
- Kritik kayıtların yanlışlıkla silinmesini engelle.
- Durum geçişlerinde optimistic concurrency mekanizmalarını değerlendir.
- Mevcut Phase 1 verilerini koru.

Yeni migration oluştur ve mevcut PostgreSQL veritabanına güvenli biçimde uygula.

## 20. UI/UX gereksinimleri

Phase 1 tasarım dilini koru.

Sponsorluk menüsü altında:

- Genel Bakış
- Firmalar
- Sponsorluk Talepleri
- Görüşmeler
- Kanban Panosu
- Anlaşmalar
- Teslimatlar
- Sponsor Yükümlülükleri

sayfalarını oluştur.

Firma ve görüşme detay sayfalarında uygun sekmeler kullan:

- Genel bilgiler
- İletişim kişileri
- Görüşmeler
- İletişim geçmişi
- Anlaşmalar
- Görevler
- Belgeler

Arayüz:

- Türkçe
- Responsive
- Profesyonel
- Tutarlı
- Filtrelenebilir
- Erişilebilir

olmalıdır.

Boş veri ve hata durumlarını tasarla. Fonksiyonel olmayan butonlar veya sahte çalışan modüller ekleme.

## 21. Örnek veri ve uçtan uca senaryo

Yalnızca development ortamında kullanılmak üzere örnek firma ve sponsorluk verileri oluştur.

Gerçek firmalarla sponsorluk anlaşması varmış gibi yanıltıcı kayıtlar oluşturma. Kurgusal firma isimleri kullan.

Aşağıdaki senaryoyu gerçek uygulama üzerinde doğrula:

1. Etkinlik Birimi Başkanı yeni bir AI Workshop etkinliği oluşturur.
2. Etkinlik için 100 kişilik ikram desteği ve 5.000 TL maddi destek talep eder.
3. Sponsorluk talepleri ilgili birimin ekranına düşer.
4. Sponsorluk Birimi Başkanı iki üyeye görev atar.
5. Üyeler farklı firmalarla görüşme başlatır.
6. Görüşmeler Kanban panosunda ilerletilir.
7. Görüşme geçmişi eklenir.
8. Bir firma ikram desteği sağlamayı kabul eder.
9. İkinci firma maddi destek sağlamayı kabul eder.
10. Anlaşmalar yetkili yönetici tarafından onaylanır.
11. Etkinliğin sponsorluk durumu güncellenir.
12. Anlaşma ve teslim durumları ayrı ayrı takip edilir.
13. Sponsor yükümlülükleri görev olarak ilgili komitelere atanır.
14. İlgili kullanıcılar bildirimlerini alır.
15. Yaklaşan teslimler ortak takvimde görüntülenir.
16. Etkinlik detay ekranından tüm sponsorluk süreci takip edilir.

## 22. Test gereksinimleri

Mevcut 37 testin geçmeye devam etmesini sağla.

Yeni unit ve integration testleri ekle.

Test edilecek senaryolar:

- Firma oluşturma ve düzenleme
- Bir firmaya birden fazla iletişim kişisi ekleme
- Aynı firmanın farklı dönemlerde sponsorluk görüşmesi oluşturması
- Etkinlikten sponsorluk talebi oluşturma
- Bir etkinliğe birden fazla farklı sponsorluk talebi ekleme
- Bir talebin birden fazla firma tarafından karşılanması
- Tekrarlanan otomatik talep oluşmasının engellenmesi
- Sponsorluk durum geçişleri
- Geçersiz durum değişikliklerinin reddedilmesi
- Görüşme geçmişi oluşturma
- Anlaşma ve gerçek teslim durumlarının ayrılması
- Kısmi destek ve kısmi teslim hesaplamaları
- Zorunlu sponsorluk taleplerine göre checklist güncellemesi
- Aynı destek tutarının tekrar sayılmasının engellenmesi
- Farklı para birimlerinin doğru gösterilmesi
- Bildirim üretimi
- Yinelenen bildirimlerin engellenmesi
- Görev entegrasyonu
- Sponsor yükümlülükleri
- Akademik dönem filtreleme
- Yetkisiz firma detay erişimi
- Yetkisiz sponsorluk güncellemesi
- Belge erişim yetkileri
- Etkinliğin iptali veya ertelenmesi
- Mevcut Phase 1 özelliklerinde regression testleri

Mümkün olduğunda gerçek PostgreSQL davranışını doğrulayan integration testleri kullan.

## 23. Dokümantasyon

Mevcut dokümantasyonu güncelle.

Özellikle:

```text
README.md
AGENTS.md
docs/architecture.md
docs/database-design.md
docs/authorization-matrix.md
docs/business-rules.md
docs/module-workflows.md
docs/development-roadmap.md
docs/verification.md
```

Ayrıca aşağıdaki dosyaları oluştur:

```text
docs/modules/sponsorship.md
docs/workflows/sponsorship-request-workflow.md
docs/workflows/sponsorship-agreement-workflow.md
docs/phase-2-report.md
```

Mermaid kullanarak sponsorluk iş akışını ve yeni veritabanı ilişkilerini dokümante et.

## 24. Phase 2 tamamlanma kriterleri

Phase 2 yalnızca aşağıdaki koşullar sağlandığında tamamlanmış kabul edilsin:

- Firma ve iletişim kişileri CRUD işlemleri çalışıyor.
- Sponsorluk talepleri çalışıyor.
- Sponsorluk CRM sistemi çalışıyor.
- Kanban ve liste görünümleri çalışıyor.
- İletişim geçmişi kaydediliyor.
- Sponsorluk anlaşmaları ve teslimatlar ayrı ayrı takip ediliyor.
- Sponsor yükümlülükleri görevlerle ilişkilendirilebiliyor.
- Etkinlik ve sponsorluk modülleri entegre çalışıyor.
- Checklist güncellemeleri doğru çalışıyor.
- Görevler, bildirimler ve ortak takvim entegre çalışıyor.
- Rol ve komite bazlı erişim kontrolü doğrulanıyor.
- Mevcut veriler korunuyor.
- Migration başarıyla uygulanıyor.
- Phase 1 testleri geçiyor.
- Yeni Phase 2 testleri geçiyor.
- Uygulama tarayıcıda doğrulanıyor.
- Dokümantasyon güncelleniyor.

## 25. Geliştirme ve teslim kuralları

- Mevcut proje mimarisini koru.
- Küçük ve doğrulanabilir adımlarla ilerle.
- Mevcut çalışır uygulamayı bozma.
- Gerçek kullanıcı verilerini silme.
- Database reset yapma.
- Yetkilendirmeyi yalnızca frontend üzerinden uygulama.
- Gereksiz bağımlılık ekleme.
- Çalışmayan özellikleri tamamlanmış gibi gösterme.
- Secret ve parola bilgilerini repository'ye ekleme.
- Benim onayım olmadan GitHub'a push yapma.
- Phase 3 kapsamındaki yarışma ve medya modüllerini bu aşamada tamamen geliştirmeye başlama.

Geliştirme tamamlandığında:

```bash
dotnet restore
dotnet build
dotnet test
dotnet build -c Release
docker compose config
```

komutlarını çalıştır.

Ortam destekliyorsa migration ve gerçek PostgreSQL bağlantısını doğrula. Uygulamayı yerelde çalıştırarak Phase 2 senaryolarını tarayıcı üzerinden test et.

Docker servisi hâlâ kapalıysa bunu açıkça belirt; çalıştıramadığın container testlerini başarılı kabul etme.

Sonuç raporunda:

- Tamamlanan özellikler
- Oluşturulan ve değiştirilen entity'ler
- Yeni veritabanı migration'ları
- Komiteler arası iş akışları
- Yetkilendirme kontrolleri
- Test sayıları ve sonuçları
- Tarayıcı doğrulamaları
- Bilinen eksikler
- Phase 3 için önerilen adımlar

yer alsın.

Şimdi mevcut kod tabanını incele ve Phase 2'yi gerçekten uygulamaya başla. Yalnızca plan hazırlamakla kalma. Çalışan, test edilmiş ve mevcut uygulamaya entegre edilmiş bir geliştirme teslim et.