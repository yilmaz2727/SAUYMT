# SAÜ YMT — Phase 3: Competition & Media Management

## 1. Mevcut proje durumu

GitHub repository: https://github.com/yilmaz2727/SAUYMT

Phase 1 ve Phase 2 tamamlanmıştır.

- .NET 10, ASP.NET Core MVC, EF Core ve PostgreSQL
- Modular Monolith ve Clean Architecture
- Kullanıcı, komite ve akademik dönem yönetimi
- Etkinlik yönetimi ve checklist
- Ortak görev yönetimi
- Dashboard ve takvim
- Sponsorluk CRM ve Kanban
- Sponsorluk talepleri, anlaşmaları ve teslimatları
- Sponsor yükümlülükleri
- Bildirim ve özel belge yönetimi
- 72 başarılı test
- Başarılı GitHub Actions CI
- MIT lisansı

Mevcut mimariyi ve çalışan özellikleri koruyarak Phase 3 geliştirmesini gerçekleştir.

## 2. Geliştirme öncesi hazırlık

- AGENTS.md dosyasını oku.
- Mevcut repository ve Git durumunu incele.
- README.md, docs/architecture.md, docs/database-design.md, docs/authorization-matrix.md ve docs/phase-2-report.md dosyalarını incele.
- Mevcut domain modellerini, servisleri, controller'ları, authorization mekanizmalarını ve UI bileşenlerini yeniden kullan.
- Main dalının güncel durumunu kontrol et.
- Kaydedilmemiş kullanıcı değişikliklerini silme.
- 72 mevcut testi çalıştır ve başlangıç durumunu doğrula.
- `feature/phase-3-competition-media` isimli geliştirme dalı oluştur.
- Mevcut PostgreSQL veritabanını yedekle ve kayıtları koru.
- Veritabanını silme veya sıfırlama.

Kısa bir uygulama planı hazırladıktan sonra doğrudan kodlamaya başla.

## 3. Yarışma Hazırlık Birimi dashboard'u

Yarışma Hazırlık Birimine özel bir dashboard oluştur.

Gösterilecek bilgiler:

- Araştırılan yarışmalar
- Başvurusu açık yarışmalar
- Yaklaşan son başvuru tarihleri
- Değerlendirme bekleyen yarışmalar
- Katılmaya karar verilen yarışmalar
- Oluşturulan takımlar
- Takım üyesi arayan projeler
- Devam eden proje hazırlıkları
- Başvurusu yapılan yarışmalar
- Finalist olan takımlar
- Kazanılan ödüller ve dereceler
- Bekleyen ve geciken görevler

Tüm veriler gerçek veritabanından hesaplanmalıdır.

Akademik dönem, kategori, durum, sorumlu kişi ve tarih aralığı filtreleri oluştur.

## 4. Yarışma araştırma havuzu

Yarışma Hazırlık Birimi üyeleri araştırdıkları yarışmaları sisteme ekleyebilmelidir.

Yarışma alanları:

- Yarışma adı
- Organizatör kurum
- Kategori
- Açıklama
- Resmî web sitesi
- Başvuru bağlantısı
- Yarışma şartnamesi bağlantısı
- Başvuru başlangıç tarihi
- Son başvuru tarihi
- Yarışma başlangıç ve bitiş tarihi
- Sonuç açıklanma tarihi
- Ülke ve şehir
- Fiziksel, çevrim içi veya hibrit katılım
- Minimum ve maksimum takım üyesi sayısı
- Katılım koşulları
- Başvuru ücreti ve para birimi
- Ödüller
- Gerekli yetkinlikler
- Önerilen teknolojiler
- Araştırmadan sorumlu kişi
- Araştırma notları
- İlgili belgeler
- Akademik dönem
- Bilginin son kontrol edildiği tarih

Kategori örnekleri:

- Yapay zekâ
- Siber güvenlik
- Yazılım geliştirme
- Hackathon
- Mobil uygulama
- Oyun geliştirme
- Robotik
- Girişimcilik
- Veri bilimi
- Diğer

Kategoriler yönetilebilir ve genişletilebilir olmalıdır.

Yarışma tarihleri henüz açıklanmamışsa sahte tarih oluşturma.

## 5. Yarışma değerlendirme süreci

Bir yarışmanın araştırılması ile kulübün yarışmaya katılmaya karar vermesini birbirinden ayır.

Yarışma değerlendirme durumları:

- Yeni keşfedildi
- Araştırılıyor
- Değerlendirme bekliyor
- Katılım önerildi
- Katılım onaylandı
- Katılım uygun görülmedi
- Sonraki dönem değerlendirilecek
- Arşivlendi

Her yarışma için değerlendirme kriterleri:

- Kulübün uzmanlık alanlarına uygunluk
- Takım oluşturma imkânı
- Kullanılabilir hazırlık süresi
- Tahmini maliyet
- Teknik gereksinimler
- Akademik katkı
- Kariyer ve networking katkısı
- Ödül potansiyeli
- Yönetim değerlendirme notu

Yarışma Hazırlık Birimi Başkanı değerlendirme yapabilmeli ve gerektiğinde yönetim kuruluna katılım önerisi gönderebilmelidir.

Bu süreci gereksiz bürokrasi oluşturmadan uygula.

## 6. Yarışma takımları

Bir yarışmaya kulüp içerisinden birden fazla takım katılabilmelidir.

Takım bilgileri:

- Takım adı
- İlgili yarışma
- Takım kaptanı
- Akademik danışman veya mentor
- Takım üyeleri
- Proje adı
- Proje açıklaması
- Kullanılan teknolojiler
- GitHub repository bağlantısı
- Proje dokümantasyonu
- Takım iletişim bağlantısı
- Tahmini bütçe
- İhtiyaç duyulan ekipmanlar
- Sponsorluk ihtiyacı
- Hazırlık durumu

Takım içindeki görevler örneğin:

- Takım kaptanı
- Backend Developer
- Frontend Developer
- Mobile Developer
- AI/ML Developer
- UI/UX Designer
- Hardware Developer
- Araştırmacı
- Sunum ve dokümantasyon sorumlusu

Takım rolleri sabit bir enum ile sınırlandırılmak zorunda değildir.

Bir kullanıcı farklı yarışmalarda farklı takımlara katılabilmelidir. Aynı yarışmada birden fazla takım üyeliğine ilişkin kural, yarışmanın şartlarına göre yapılandırılabilmelidir.

Takım üye sınırı yarışma kurallarıyla uyumlu olmalıdır.

## 7. Takım üyesi ihtiyaçları ve başvurular

Yarışmaya katılmak isteyen ancak takımı olmayan kulüp üyeleri için takım üyesi arama sistemi oluştur.

Takımlar ihtiyaç duydukları rolü ilan edebilsin.

İlan alanları:

- İhtiyaç duyulan rol
- Aranan yetkinlikler
- Açıklama
- Açık kontenjan
- Başvuru son tarihi
- İlan durumu

Aktif kulüp üyeleri uygun ilanları görüntüleyebilsin ve başvuru gönderebilsin.

Başvuru bilgileri:

- Başvuran kullanıcı
- Motivasyon açıklaması
- Teknik deneyim
- GitHub veya portföy bağlantısı
- Başvuru tarihi
- Başvuru durumu

Takım kaptanı veya yetkili komite yöneticisi başvuruyu kabul veya reddedebilmelidir.

Başvuru kabulü ile takım üyeliği oluşturma işlemi tutarlı ve tekrarlanan işlemlere karşı güvenli olmalıdır.

## 8. Yarışma başvuru ve katılım takibi

Yarışmanın genel durumuyla bir takımın yarışmaya başvuru durumunu ayrı modelle.

Takım başvuru durumları:

- Takım oluşturuluyor
- Proje fikri hazırlanıyor
- Başvuru hazırlanıyor
- Başvuru tamamlandı
- Başvuru gönderildi
- Sonuç bekleniyor
- Kabul edildi
- Ön elemeyi geçti
- Finalist
- Yarışma tamamlandı
- Elendi
- Başvuru geri çekildi

Başvuru bilgileri:

- Başvuru numarası
- Başvuru tarihi
- Başvuru belgeleri
- Sonuç tarihi
- Değerlendirme notları
- Başarı ve derece bilgileri
- Ödül bilgileri

Bir yarışmanın farklı aşamaları olabilir. Dinamik aşama tanımlama ve aşama bazlı sonuç takibi sağla.

Sistem yarışmanın resmî web sitesine otomatik başvuru yaptığını iddia etmemelidir. Bu aşamada başvuru süreci kurum içi takip olarak uygulanmalıdır.

## 9. Yarışma hazırlık checklist'i

Her takımın yarışmaya hazırlanırken tamamlaması gereken maddeler bulunmalıdır.

Örnek checklist:

- Yarışma şartnamesi incelendi.
- Takım oluşturuldu.
- Takım rolleri belirlendi.
- Proje fikri kesinleştirildi.
- Başvuru belgeleri hazırlandı.
- Başvuru gönderildi.
- GitHub repository oluşturuldu.
- Prototip hazırlandı.
- Testler tamamlandı.
- Sunum hazırlandı.
- Demo videosu hazırlandı.
- Final teslimi gerçekleştirildi.
- Yarışma sonrası rapor hazırlandı.

Her maddeye:

- Sorumlu kişi
- Son teslim tarihi
- Açıklama
- Durum
- Zorunlu veya isteğe bağlı bilgisi
- Uygulanamaz seçeneği

eklenebilmelidir.

Mevcut etkinlik checklist davranışını yeniden kullan veya ortak iş kurallarını uygun biçimde paylaş.

Yarışma hazırlık yüzdesini gerçek tamamlanma durumundan hesapla.

## 10. Yarışma ve görev sistemi entegrasyonu

Yeni bir görev sistemi oluşturma.

Mevcut WorkItem altyapısını kullan.

Görevler yarışma ve yarışma takımı kayıtlarıyla güvenli biçimde ilişkilendirilebilmelidir.

Örnek görevler:

- Yarışma araştırması
- Şartname analizi
- Takım üyesi bulma
- Sistem mimarisi hazırlama
- Backend geliştirme
- Frontend geliştirme
- Prototip oluşturma
- Test gerçekleştirme
- Başvuru formu hazırlama
- Sunum hazırlama

Yarışma görevleri:

- Takım detayında
- Komite görev görünümünde
- Kişisel görevler ekranında
- Ortak takvimde

yetkiye uygun biçimde görüntülenmelidir.

## 11. Yarışma ve sponsorluk entegrasyonu

Bir yarışma takımı finansal veya ayni desteğe ihtiyaç duyabilir.

Örnek ihtiyaçlar:

- Ulaşım
- Konaklama
- Başvuru ücreti
- Donanım
- Yazılım lisansı
- Eğitim
- Prototip malzemeleri

Mevcut Phase 2 sponsorluk altyapısını incele.

Sponsorluk taleplerinin yalnızca etkinliklere değil, yarışma takımlarına da bağlanabilmesini sağlayacak güvenli bir genişletme yap.

Mevcut etkinlik-sponsorluk ilişkilerini bozma.

- Yarışma talepleri sponsorluk birimine iletilsin.
- İlgili sorumlulara bildirim gönderilsin.
- Talepler mevcut CRM üzerinden yönetilsin.
- Anlaşma ve teslimatlar ayrı takip edilsin.
- Sağlanan destek yarışma takımının detayına yansısın.
- Aynı destek tutarı birden fazla kaynakta tekrar sayılmasın.

Sponsorluk taleplerini desteklemek için sahte etkinlik kayıtları oluşturma. Tipli foreign key ilişkileri ve tutarlı veri bütünlüğü kullan.

Bu değişikliğin Phase 2 üzerindeki etkisini regression testleriyle doğrula.

## 12. Medya ve Tasarım Birimi dashboard'u

Medya ve Tasarım Birimine özel dashboard oluştur.

Gösterilecek bilgiler:

- Yeni gelen tasarım talepleri
- Sorumlu atanmamış talepler
- Devam eden tasarımlar
- İnceleme bekleyen tasarımlar
- Revizyon gereken tasarımlar
- Onaylanan içerikler
- Paylaşımı yaklaşan içerikler
- Geciken işler
- Sponsor yükümlülükleri
- Komite üyelerinin iş yükü
- İçerik paylaşım takvimi

Gerçek veritabanı verilerini kullan.

## 13. Merkezi medya ve tasarım talepleri

Yetkili komite kullanıcıları medya birimine tasarım veya içerik talebi gönderebilmelidir.

Talep kaynakları:

- Etkinlik
- Yarışma
- Yarışma takımı
- Sponsorluk anlaşması veya yükümlülüğü
- Yönetim duyurusu
- Genel kulüp içeriği

Medya talep alanları:

- Talep başlığı
- Talep açıklaması
- İlgili kaynak
- Talebi oluşturan kişi
- Talebi oluşturan komite
- İçerik türü
- Tasarım boyutları ve formatı
- İçerikte bulunması gereken bilgiler
- Referans görseller
- Sponsor logoları ve kullanım gereksinimleri
- Hedef kitle
- Talep önceliği
- Tasarım teslim tarihi
- Planlanan paylaşım tarihi
- Medya birimindeki sorumlu kişi veya kişiler
- Ek belgeler

İçerik türleri:

- Etkinlik afişi
- Instagram gönderisi
- Instagram hikâyesi
- LinkedIn gönderisi
- Video veya Reels
- Sertifika
- Duyuru
- Sunum tasarımı
- Sponsor tanıtımı
- Etkinlik sonrası paylaşım
- Fotoğraf ve video düzenleme
- Diğer

## 14. Medya iş akışı

Medya talepleri aşağıdaki durumlarla yönetilebilmelidir:

1. Yeni talep
2. İnceleniyor
3. Sorumlu atandı
4. Tasarlanıyor
5. İnceleme bekliyor
6. Revizyon gerekli
7. Onaylandı
8. Paylaşım planlandı
9. Paylaşıldı
10. İptal edildi

Geçerli durum geçişlerini backend seviyesinde uygula.

Her önemli durum değişikliğinde:

- Önceki durum
- Yeni durum
- İşlemi yapan kişi
- Tarih
- Açıklama

bilgilerini kaydet.

Medya birimine liste ve sürükle bırak Kanban görünümleri oluştur.

Mevcut sponsorluk Kanban bileşenlerinin uygun olanlarını yeniden kullan.

Kullanıcının yetkisiz veya geçersiz bir durum değişikliği yapmasını engelle.

## 15. Tasarım dosyaları ve versiyon yönetimi

Her medya talebine birden fazla tasarım dosyası yüklenebilmelidir.

Tasarım versiyonları:

- V1 — İlk tasarım
- V2 — Revizyon
- V3 — Sonraki revizyon
- Onaylanan final versiyonu

Her versiyon için:

- Versiyon numarası
- Dosya veya dosyalar
- Yükleyen kullanıcı
- Yükleme tarihi
- Tasarım açıklaması
- Revizyon notları
- İnceleme durumu
- İnceleyen kullanıcı
- Onay veya ret tarihi

saklanmalıdır.

Eski tasarım versiyonlarını silerek yeni dosyayla değiştirme.

Hangi versiyonun final olarak onaylandığı açık olmalıdır.

Yeni revizyon yüklemek önceki onayı kontrolsüz şekilde yeni versiyona taşımamalıdır.

Dosyalar mevcut güvenli belge yükleme altyapısı üzerinden yönetilmelidir.

Görseller için yetkili kullanıcıların erişebileceği önizleme özelliği oluştur.

## 16. Tasarım inceleme ve onay süreci

Medya birimi üyesi hazırladığı tasarımı incelemeye gönderebilmeli.

Yetkili medya yöneticisi veya ilgili talep sahibi:

- Tasarımı inceleyebilmeli.
- Yorum ekleyebilmeli.
- Revizyon talep edebilmeli.
- Tasarımı onaylayabilmeli.

Yönetim onayı gerektiren içerikler için ek onay adımı yapılandırılabilmelidir.

Her onay belirli tasarım versiyonuna ait olmalıdır.

Onaylayan kullanıcı, açıklama ve tarih bilgileri saklanmalıdır.

Talep sahibi komitenin onay sürecinde hangi işlemleri yapabileceğini authorization matrix içerisinde açıkça tanımla.

## 17. Sosyal medya içerik planlama

Onaylanmış medya içerikleri için bir paylaşım planı oluştur.

Desteklenen platformlar:

- Instagram
- LinkedIn
- X
- YouTube
- Kulüp web sitesi
- WhatsApp duyuru grubu
- Diğer

Her paylaşım planında:

- İlgili medya içeriği
- Platform
- Planlanan tarih ve saat
- Paylaşım metni
- Hashtag'ler
- Sorumlu kişi
- Onaylanan medya versiyonu
- Paylaşım durumu
- Gerçek paylaşım tarihi
- Yayınlanan gönderinin bağlantısı

bulunmalıdır.

Aynı içerik birden fazla platformda farklı zamanlarda paylaşılabilmelidir.

Paylaşım durumları:

- Taslak
- Planlandı
- Paylaşılmayı bekliyor
- Paylaşıldı
- Ertelendi
- İptal edildi

Bu aşamada Instagram veya LinkedIn'e otomatik paylaşım entegrasyonu oluşturmak zorunlu değildir.

Gerçek API entegrasyonu olmadığı sürece otomatik paylaşım yapıldığına dair yanıltıcı bir arayüz oluşturma.

## 18. Etkinlik ve medya entegrasyonu

Etkinlik detay sayfasına Medya ve Tasarım bölümü ekle.

Etkinlik birimi şu talepleri oluşturabilmelidir:

- Etkinlik afişi
- Konuk tanıtım gönderisi
- Sosyal medya duyurusu
- Geri sayım gönderisi
- Katılım sertifikası
- Etkinlik sonrası teşekkür paylaşımı
- Etkinlik fotoğraf ve video düzenlemesi

İş akışı:

1. Etkinlik birimi medya talebi oluşturur.
2. Talep medya biriminin dashboard'una düşer.
3. Medya birimi başkanı sorumlu atar.
4. Tasarımcı dosyalarını yükler.
5. Yetkili kullanıcı tasarımı inceler.
6. Gerekiyorsa revizyon ister.
7. Final tasarım onaylanır.
8. Paylaşım planı oluşturulur.
9. İçerik paylaşıldığında gerçek paylaşım bilgisi girilir.
10. Etkinlik detayında güncel durum gösterilir.

Etkinlik checklist'inde:

- Afiş hazırlandı.
- Sosyal medya duyurusu yapıldı.
- Sertifikalar hazırlandı.

gibi maddeleri ilgili gerçek medya işlemine göre güncelle.

Tasarım onayı ile sosyal medyada paylaşım yapılmasını birbirine karıştırma.

Bir etkinliğe ait zorunlu birden fazla medya talebi varsa checklist tüm gerekli talepleri dikkate almalıdır.

Yinelenen otomatik talepler ve görevler oluşmasını engelle.

## 19. Sponsorluk ve medya entegrasyonu

Phase 2 kapsamında mevcut SponsorObligation modelini ve ortak görev ilişkilerini incele.

Sponsorun aşağıdaki yükümlülükleri için medya talebi oluşturulabilmelidir:

- Firma logosunun afişe eklenmesi
- Sponsor teşekkür gönderisi
- LinkedIn paylaşımı
- Instagram hikâyesi
- Firma tanıtım videosu
- Etkinlik sonrası sponsor görünürlük raporu

Sponsor yükümlülüğü, medya talebi ve ilgili ortak görev arasında tutarlı ilişki oluştur.

Mevcut Phase 2 sponsor yükümlülük görevlerini koru.

Yeni medya talepleri oluşturulduğunda aynı yükümlülük için gereksiz ikinci bir görev oluşturma.

Sponsor logosunun hazırlanması, tasarımın onaylanması ve gönderinin yayımlanması ayrı ayrı takip edilmelidir.

Sponsor yükümlülüğünü ancak ilgili iş kuralı ve tamamlanma kanıtı sağlandığında tamamlandı olarak işaretle.

Sponsorluk birimi üyeleri hassas medya verilerine kontrolsüz erişmeden ilgili yükümlülüğün durumunu takip edebilmelidir.

## 20. Yarışma ve medya entegrasyonu

Yarışma Hazırlık Birimi şu içerikler için medya talebi gönderebilsin:

- Takım üyesi arama duyurusu
- Yarışma başvuru duyurusu
- Takım tanıtımı
- Finalist duyurusu
- Yarışma başarı ve ödül paylaşımı
- Proje tanıtım görseli

Yarışma veya takım bilgileri medya talebinde yetkiye uygun olarak görüntülenebilsin.

Yarışma sonucu paylaşılırken henüz doğrulanmamış derece veya başarı bilgisini otomatik olarak kesin sonuç şeklinde kullanma.

## 21. Etkinlik fotoğraf ve video arşivi

Medya biriminin geçmiş etkinliklere ait görsel ve medya dosyalarını organize edebileceği arşiv oluştur.

Alanlar:

- İlgili etkinlik
- Albüm adı
- Açıklama
- Fotoğraf veya video dosyaları
- Çekim tarihi
- Yükleyen kullanıcı
- Erişim yetkisi
- Yayınlanabilirlik durumu

Dosyalar varsayılan olarak özel olmalıdır.

Katılımcı görselleri ve kişisel veriler kontrolsüz biçimde herkese açık hale getirilmemelidir.

Büyük video dosyaları için yapılandırılabilir dosya boyutu sınırları kullan.

Var olan güvenli dosya depolama mekanizmasını koru.

## 22. Ortak takvim entegrasyonu

Mevcut kulüp takvimine şu kayıtları ekle:

- Yarışma başvuru başlangıç tarihleri
- Son başvuru tarihleri
- Yarışma aşamaları
- Takım görev teslimleri
- Yarışma sonuç tarihleri
- Medya teslim tarihleri
- Tasarım inceleme tarihleri
- Sosyal medya paylaşım tarihleri

Yarışma, medya, sponsorluk ve etkinlik kayıtları ayırt edilebilir renklerle gösterilmelidir.

Mevcut takvim görünümleri ve yetkilendirme altyapısı korunmalıdır.

Aynı görevi hem kaynak kaydı hem görev kaydı olarak gereksiz yere iki kez gösterme.

Tarihleri UTC saklama ve Europe/Istanbul gösterim kurallarını koru.

## 23. Bildirim ve hatırlatma sistemi

Mevcut kalıcı bildirim ve SignalR altyapısını genişlet.

Yeni bildirim türleri:

- Yeni yarışma önerisi
- Yarışma değerlendirme sonucu
- Yaklaşan yarışma başvuru tarihi
- Yeni takım üyeliği başvurusu
- Takıma kabul veya ret
- Yarışma görevi ataması
- Yeni medya talebi
- Medya sorumlusu ataması
- Tasarım inceleme talebi
- Revizyon talebi
- Final tasarım onayı
- Yaklaşan paylaşım tarihi
- Geciken medya teslimi
- Sponsor medya yükümlülüğü

Hatırlatma süreleri yapılandırılabilir olmalıdır.

Aynı olay için tekrar eden gereksiz bildirimler oluşturma.

Bildirim hedeflerine erişimde yetkilendirmeyi yeniden kontrol et.

## 24. Yetkilendirme

Mevcut committee-based ve resource-based authorization yaklaşımını koru.

Komite yetkilerini yalnızca komite adının metinsel karşılaştırmasıyla belirleme.

Mevcut Sponsorship routing flag yaklaşımını ve komite modelini incele. Yarışma ve medya modülleri için tutarlı, yönetilebilir bir yetkilendirme ve yönlendirme modeli oluştur.

### Yönetim kurulu

- Yetkisine uygun yarışma ve medya raporlarına erişebilir.
- Gerektiğinde yarışma katılım ve medya onaylarını yönetebilir.
- Komiteler arası iş akışlarını takip edebilir.

### Yarışma Hazırlık Birimi Başkanı

- Yarışmaları yönetebilir.
- Araştırma görevleri atayabilir.
- Yarışma değerlendirmelerini yönetebilir.
- Takım oluşturabilir ve takip edebilir.

### Yarışma Hazırlık Birimi Üyesi

- Yetkisi dahilinde yarışma araştırması ekleyebilir.
- Kendisine atanmış görevleri yönetebilir.
- Yarışma ve takım süreçlerini güncelleyebilir.

### Takım kaptanı

- Kendi takımının üyelerini ve ilanlarını yönetebilir.
- Takım başvurularını değerlendirebilir.
- İlgili yarışma görevlerini yönetebilir.

### Takım üyesi

- Kendi takımının izin verilen bilgilerine erişebilir.
- Kendisine atanmış görevleri yönetebilir.

### Medya ve Tasarım Birimi Başkanı

- Medya taleplerini yönetebilir.
- Üyelere talep ve görev atayabilir.
- Tasarımları inceleyebilir ve onaylayabilir.
- İçerik paylaşım takvimini yönetebilir.

### Medya ve Tasarım Birimi Üyesi

- Kendisine atanmış tasarım taleplerini yönetebilir.
- Yeni tasarım versiyonu yükleyebilir.
- Tasarımları incelemeye gönderebilir.

### Diğer komiteler

- Yetkili oldukları kaynaklar üzerinden medya talebi oluşturabilir.
- Kendi taleplerinin durumunu takip edebilir.
- İzin verilen onay ve revizyon işlemlerini yapabilir.

IDOR, doğrudan URL erişimi, dosya indirme ve AJAX işlemleri dahil tüm backend yetki kontrollerini uygula.

## 25. Veritabanı modeli

Mevcut entity'leri inceleyerek ihtiyaçlara göre aşağıdaki modelleri değerlendir:

```text
Competition
CompetitionCategory
CompetitionEvaluation
CompetitionStage
CompetitionTeam
CompetitionTeamMember
CompetitionTeamRole
CompetitionTeamOpening
CompetitionTeamApplication
CompetitionTeamRegistration
CompetitionTeamStageResult
CompetitionChecklistItem

MediaRequest
MediaRequestAssignment
MediaContent
MediaContentVersion
MediaReview
MediaStatusHistory
MediaPublishingPlan
MediaAlbum
MediaAlbumItem
```

Bu liste kesin değildir.

Mevcut domain yapısına uygun, gereksiz karmaşıklıktan uzak bir model oluştur.

SponsorshipRequest, WorkItem, Document, Notification, Committee ve EventChecklistItem modellerini yalnızca gerektiği ölçüde genişlet.

İlişkilerde:

- Foreign key bütünlüğü
- Unique constraint
- Uygun index'ler
- Optimistic concurrency
- Güvenli silme ve arşivleme
- Akademik dönem kapsamı
- Idempotency
- Audit bilgileri

kurallarını koru.

Yeni migration'ların mevcut Phase 1 ve Phase 2 kayıtlarını bozmadığını doğrula.

## 26. UI/UX

Mevcut profesyonel Türkçe panel tasarımını koru.

Yarışma menüleri:

```text
Yarışma Hazırlık
  Genel Bakış
  Yarışmalar
  Değerlendirmeler
  Takımlar
  Takım Üyesi İlanları
  Başvurular
  Yarışma Takvimi
```

Medya menüleri:

```text
Medya ve Tasarım
  Genel Bakış
  Tasarım Talepleri
  Kanban Panosu
  İnceleme ve Onay
  İçerik Takvimi
  Fotoğraf ve Video Arşivi
```

Sistem şu özellikleri desteklemeye devam etmelidir:

- Responsive arayüz
- Açık ve koyu tema
- Filtreleme ve arama
- Pagination
- Yetkiye uygun sidebar
- Anlaşılır validation mesajları
- Boş veri durumları
- Erişilebilir formlar
- Klavye ile kullanılabilir alternatif işlemler

Sadece görsel olarak mevcut olan, işlevsiz buton veya menüler ekleme.

## 27. Uçtan uca test senaryosu — Yarışma

Development ortamında kurgusal bir AI Hackathon kaydı üzerinden aşağıdaki senaryoyu doğrula:

1. Yarışma birimi üyesi yarışmayı araştırıp sisteme ekler.
2. Komite başkanı yarışmayı değerlendirir.
3. Kulübün yarışmaya katılımı onaylanır.
4. Bir yarışma takımı oluşturulur.
5. Takım kaptanı belirlenir.
6. Backend ve AI Developer için takım üyesi ilanları açılır.
7. Kulüp üyeleri ilana başvurur.
8. Yetkili kullanıcı uygun başvuruları kabul eder.
9. Takım üyelikleri oluşturulur.
10. Yarışma hazırlık görevleri atanır.
11. Takım ulaşım ve donanım sponsorluğu talep eder.
12. Sponsorluk birimi mevcut CRM üzerinden talebi yönetir.
13. Takım başvuru belgelerini yükler.
14. Yarışma başvuru durumu güncellenir.
15. Yaklaşan tarihler ortak takvim ve bildirimlerde görünür.
16. Yarışma sonucu kaydedilir.
17. Yarışma birimi medya birimine başarı duyurusu talebi gönderir.

## 28. Uçtan uca test senaryosu — Medya

Kurgusal AI Workshop etkinliği üzerinden:

1. Etkinlik birimi afiş talebi oluşturur.
2. Medya başkanı talebi ilgili tasarımcıya atar.
3. Tasarımcı V1 görselini yükler.
4. İnceleyen kullanıcı revizyon ister.
5. Tasarımcı V2 görselini yükler.
6. Yetkili kullanıcı V2'yi onaylar.
7. Instagram ve LinkedIn için ayrı paylaşım planları oluşturulur.
8. Sponsor logosunun ilgili tasarımda kullanılması takip edilir.
9. Afiş onayı etkinlik checklist'ine yansır.
10. Duyuru checklist maddesi paylaşım yapılana kadar tamamlanmaz.
11. Gerçek paylaşım bilgisi girilir.
12. İlgili sponsor yükümlülüğü gerekli kanıtla tamamlanır.
13. Etkinlik sonrası medya dosyaları özel arşive yüklenir.
14. Yetkisiz kullanıcıların tasarım ve arşiv dosyalarına erişemediği doğrulanır.

## 29. Test gereksinimleri

Mevcut 72 testin geçmeye devam etmesini sağla.

Yeni unit ve PostgreSQL/HTTP integration testler ekle.

Özellikle:

- Yarışma CRUD
- Yarışma tarih doğrulama
- Yarışma değerlendirme
- Takım oluşturma
- Takım üye sınırları
- Takım ilanları ve başvurular
- Yinelenen takım üyeliğinin önlenmesi
- Yetkisiz takım erişimi
- Yarışma başvuru durum geçişleri
- Checklist yüzdesi hesaplama
- Yarışma görevlerinin ilişkilendirilmesi
- Yarışma sponsorluk talepleri
- Phase 2 sponsorluk regression testleri
- Medya talepleri
- Geçerli ve geçersiz medya durum geçişleri
- Medya görev ataması
- Tasarım versiyonlarının korunması
- Versiyona özel tasarım onayı
- Revizyon sonrası onay kuralları
- Paylaşım planı oluşturma
- Onaylanmamış tasarımın paylaşım planına eklenmesinin engellenmesi
- Etkinlik checklist senkronizasyonu
- Sponsor yükümlülüğü entegrasyonu
- Yinelenen görev ve bildirimlerin engellenmesi
- Özel dosya erişim yetkileri
- Akademik dönem filtreleme
- Komiteler arası yetkisiz erişim
- Takvim entegrasyonu
- Phase 1 ve Phase 2 regression davranışları

Testleri yalnızca yazmakla kalma, gerçekten çalıştır.

## 30. Güvenlik ve açık kaynak repository kuralları

Repo public olduğu için özellikle dikkat et:

- Gerçek kullanıcı bilgilerini commit etme.
- Gerçek sponsor iletişim bilgilerini commit etme.
- Connection string ve parola yükleme.
- `.local/` dosyalarını yükleme.
- PostgreSQL yedeklerini yükleme.
- Ekran görüntülerindeki kişisel bilgileri yükleme.
- Üretim verilerini development seed data olarak kullanma.
- Kullanıcı ve oturum secret'larını Git geçmişine dahil etme.

Development örnekleri kurgusal olmalıdır.

Mevcut MIT lisansını koru.

## 31. Bilinen Phase 2 sorunları

Phase 2 raporunda belirtilen teknik borçları dikkate al:

- Kanban pagination sınırları
- Bazı EF Core sorgularındaki query splitting uyarıları
- Docker daemon erişim sorunu
- Yüksek veri hacminde performans doğrulaması

Phase 3'ü engelleyen veya yeni modülleri doğrudan etkileyen sorunları çöz.

İlgisiz geniş çaplı refactoring yapma.

Docker kullanılabilir durumdaysa gerçek container çalıştırma ve testlerini doğrula. Kullanılamıyorsa bunu raporda belirt.

## 32. Dokümantasyon

Mevcut dokümantasyonu güncelle:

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

Yeni belgeler:

```text
docs/modules/competition.md
docs/modules/media.md
docs/workflows/competition-workflow.md
docs/workflows/media-request-workflow.md
docs/workflows/media-approval-workflow.md
docs/phase-3-report.md
```

Mermaid diyagramlarıyla yarışma katılım, takım oluşturma, medya onay ve komiteler arası entegrasyon süreçlerini açıkla.

Yeni migration'ları, entity ilişkilerini ve önemli mimari kararları dokümante et.

## 33. Tamamlanma kriterleri

Phase 3 aşağıdaki koşullar sağlandığında tamamlanmış kabul edilsin:

- Yarışma araştırma havuzu çalışıyor.
- Yarışma değerlendirme sistemi çalışıyor.
- Takım oluşturma ve üye yönetimi çalışıyor.
- Takım üyesi ilanları ve başvurular çalışıyor.
- Yarışma hazırlık checklist'i çalışıyor.
- Yarışma başvuru ve sonuç takibi çalışıyor.
- Yarışma sponsorluk entegrasyonu çalışıyor.
- Medya talepleri ve görev atamaları çalışıyor.
- Medya Kanban panosu çalışıyor.
- Tasarım versiyonlama ve revizyon sistemi çalışıyor.
- Onay süreci çalışıyor.
- Sosyal medya paylaşım planlaması çalışıyor.
- Etkinlik ve medya entegrasyonu çalışıyor.
- Sponsor yükümlülükleri medya sürecine bağlanıyor.
- Yarışma ve medya entegrasyonu çalışıyor.
- Ortak takvim ve bildirimler doğru çalışıyor.
- Yetki kontrolleri doğrulanıyor.
- Mevcut veriler korunuyor.
- Migration uygulanıyor.
- Mevcut 72 test ve yeni testler geçiyor.
- Tarayıcı üzerinden uçtan uca senaryolar doğrulanıyor.
- Dokümantasyon tamamlanıyor.

## 34. Git ve teslim süreci

Geliştirmeyi `feature/phase-3-competition-media` dalında gerçekleştir.

Mantıksal ve anlaşılır commit'ler oluştur.

Önerilen commit sıralaması:

- Competition domain and persistence
- Competition management and evaluation
- Competition teams and recruitment
- Competition task and sponsorship integration
- Media domain and persistence
- Media request and Kanban workflows
- Media versioning and approval
- Publishing calendar and media archive
- Event and sponsorship media integration
- Authorization and regression tests
- Phase 3 documentation

Benim onayım olmadan main dalına merge yapma.

Benim onayım olmadan GitHub'a push yapma.

## 35. Son doğrulama

Geliştirme sonunda aşağıdaki işlemleri çalıştır:

```bash
dotnet restore
dotnet build
dotnet test
dotnet build -c Release
docker compose config
```

Mevcut PostgreSQL veritabanına yeni migration'ları güvenli şekilde uygula.

Migration model tutarlılığını doğrula.

Uygulamayı yerelde çalıştır ve farklı rollerde kullanıcılarla tarayıcı testleri gerçekleştir.

Sonuç raporunda:

- Tamamlanan modüller
- Oluşturulan ve değiştirilen entity'ler
- Migration bilgileri
- Komiteler arası iş akışları
- Eski ve yeni test sonuçları
- Tarayıcı doğrulama sonuçları
- Git branch ve commit durumu
- Bilinen sınırlamalar
- Phase 4 için öneriler

bulunsun.

Phase 4 kapsamındaki kapsamlı finans, SKS ve toplantı modüllerini henüz geliştirme.

Şimdi mevcut kod tabanını incele, kısa bir plan oluştur ve Phase 3 geliştirmesine başla. Yalnızca plan hazırlama; çalışan, test edilmiş ve mevcut uygulamayla entegre edilmiş gerçek bir geliştirme teslim et.