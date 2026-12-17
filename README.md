# PatiCare | Veteriner Kliniği Randevu ve Hasta Takip Sistemi

**Sakarya Üniversitesi · Web Programlama · 2026–2027 Güz Dönemi**

| Öğrenci numarası | Adı soyadı | Ders grubu | Çalışma |
|---|---|---|---|
| G231210562 | SALAHELDEN ABO HASHEM | 2. Öğretim A | Bireysel |

[GitHub deposu](https://github.com/abohashem9639/vet-clinic) · [Kurulum](#kurulum) · [Veri modeli](#veri-modeli) · [Uygulama ekranları](#uygulama-ekranları) · [REST API](#rest-api) · [MCP deneyleri](#mcp-deneyleri)

## Projenin amacı

PatiCare, Serdivan’da tek bir veteriner kliniğinin randevu ve hasta kayıtlarını yönetir. Üye, hayvanı için bir hizmet seçtiğinde sistem o hizmeti veren hekimlerin çalışma günlerini ve uygun saatlerini gösterir. Hekim talebi değerlendirir ve muayene sonrasında notunu kaydeder. Üye, geçmiş randevularından bu nota, hayvanın profilinden de aşı geçmişine ulaşır.

| Rol | İşlemler |
|---|---|
| Yönetici (`Admin`) | Hizmetleri, uzmanlık alanlarını, hekim hesaplarını ve haftalık çalışma saatlerini yönetir. Tarih aralığına göre hizmet ve ciro raporunu inceler. |
| Veteriner hekim (`Veteriner`) | Profilini ve çalışma planını görür. Kendisine gelen talepleri onaylar veya gerekçeyle reddeder. Muayene notunu girerek randevuyu tamamlar. |
| Üye (`Uye`) | Kendi hayvanlarını ve aşı kayıtlarını ekler, görüntüler, düzenler ve siler. Randevu oluşturur, listeler, düzenler ve iptal eder. İptal edilen veya reddedilen taleplerini silebilir. |

## Kurulum

.NET 10 SDK ve HTTPS geliştirme sertifikasıyla yerel olarak çalıştırılabilir. SQLite için ayrı bir veritabanı sunucusu gerekmez.

```powershell
git clone https://github.com/abohashem9639/vet-clinic.git
cd vet-clinic/VetClinic
dotnet restore
dotnet dev-certs https --trust
dotnet run --launch-profile https
```

[Uygulamayı aç](https://localhost:7007) · [Giriş yap](https://localhost:7007/Account/Login) · [Üye ol](https://localhost:7007/Account/Register)

İlk açılışta [DbSeeder](VetClinic/Data/DbSeeder.cs) EF Core migration dosyalarını uygular. `vetclinic.db` içinde roller, yönetici hesabı, klinik, çalışma saatleri, uzmanlıklar ve başlangıç hizmetleri oluşturulur. Ekran görüntülerindeki örnek üye ve randevu kayıtları kuruluma dahil değildir.

1. Yönetici hesabı `g231210562@sakarya.edu.tr` ile giriş yapın. Ders için tanımlanan ilk parola yerel `SeedAdmin` ayarındadır.
2. **Veteriner hekimler** bölümünden bir hekim oluşturun. Aktif bir hizmet atayıp **Çalışma saatleri** ekranında en az bir gün için çalışma aralığı belirleyin.
3. Ayrı bir üye hesabı açın. **Hayvanlarım** bölümüne bir hayvan ekleyip **Randevularım → Randevu al** üzerinden talep gönderin.
4. Hekim hesabıyla talebi onaylayın. Üye hesabına dönüp durum değişikliğini kontrol edin.

## Mimari ve iş kuralları

ASP.NET Core MVC (.NET 10) uygulamasında Razor görünümleri, Bootstrap 5, jQuery ve JavaScript kullanıldı. Identity oturum ve rol yönetimini, EF Core Code First ile SQLite veri erişimini sağlar. [Program.cs](VetClinic/Program.cs) servisleri ve yetkilendirme kurallarını tanımlar.

- **Ortak servisler.** MVC, REST API ve MCP randevu işlemlerinde aynı [AppointmentManager](VetClinic/Services/AppointmentManager.cs) sınıfını kullanır. Hayvan ve aşı kayıtlarını [PetManager](VetClinic/Services/PetManager.cs), hekim işlemlerini [VisitManager](VetClinic/Services/VisitManager.cs) yürütür.
- **Saat hesabı.** Sistem 60 gün sonrasına kadar, 15 dakikalık adımlarla başlangıç saati üretir. Örneğin 10.00–10.30 arasında dolu olan bir hekime 10.15’te yeni randevu verilemez. Hizmetin tamamı çalışma aralığına sığmalıdır. Kayıt sırasında uygunluk yeniden kontrol edilir.
- **Durumlar.** Bekleyen ve onaylanan randevular saati kapatır. Ret veya iptal sonrasında saat yeniden kullanılabilir. Üye yalnızca başlamamış, bekleyen veya onaylanmış bir randevuyu iptal edebilir.
- **Doğrulama ve erişim.** Formlarda istemci ve sunucu tarafında doğrulama yapılır. Üye kimliği oturumdan veya doğrulanmış MCP anahtarından alınır. Sorgular kayıt numarasıyla birlikte sahipliğe göre süzülür. Böylece başka bir üyeye ait kayıt numarasını bilmek erişim sağlamaz.

## Veri modeli

[ApplicationDbContext](VetClinic/Data/ApplicationDbContext.cs) içindeki temel tablolar ve ilişkiler aşağıdadır. Okunabilirlik için Identity’nin yardımcı tabloları ve bazı sütunlar gösterilmedi.

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : "rol ataması"
    AspNetRoles ||--o{ AspNetUserRoles : "rol"
    AspNetUsers ||--o| Veterinarians : "hekim profili"
    AspNetUsers ||--o{ Pets : "sahip"
    Pets ||--o{ VaccinationRecords : "aşı geçmişi"
    Pets ||--o| PetPhotos : "profil fotoğrafı"
    Pets ||--o{ Appointments : "hasta"
    Veterinarians ||--o{ Appointments : "hekim"
    Services ||--o{ Appointments : "hizmet"
    Veterinarians ||--o{ VetAvailabilities : "haftalık plan"
    Clinics ||--o{ ClinicWorkingHours : "açılış saatleri"
    Veterinarians ||--o{ VeterinarianServices : "sunar"
    Services ||--o{ VeterinarianServices : "atanır"
    Veterinarians ||--o{ VeterinarianSpecialties : "uzmanlaşır"
    Specialties ||--o{ VeterinarianSpecialties : "atanır"
    AspNetUsers {
        string Id PK
        string Email
    }
    Veterinarians {
        int Id PK
        string UserId FK
        string Title
        bool IsActive
    }
    Pets {
        int Id PK
        string OwnerId FK
        string Name
        int Species
        date BirthDate
    }
    PetPhotos {
        int PetId PK, FK
        blob Content
    }
    VaccinationRecords {
        int Id PK
        int PetId FK
        string VaccineName
        date DateGiven
        date NextDoseDate
    }
    Services {
        int Id PK
        string Name
        int DurationMinutes
        decimal Price
    }
    Appointments {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        datetime StartTime
        int DurationMinutes
        decimal Price
        int Status
        string ExaminationNote
    }
```

Her randevuda hizmetin o günkü süresi ve ücreti saklanır. Örneğin genel muayene ücreti değişse bile eski randevuların tutarı ve geçmiş dönem cirosu değişmez. Tek kliniğin açılış saatleri hekimlerin haftalık planlarını sınırlar.

## Uygulama ekranları

Aşağıdaki ekranlar ayrı bir deneme veritabanından alınmıştır.

### Yönetici · Genel bakış

Yönetici, bekleyen talepleri ve klinik çalışma saatlerini aynı ekranda takip eder.

![Yönetici ekranındaki randevu sayıları ve klinik özeti](docs/images/admin.png)

### Yönetici · Klinik çalışma saatleri

**Genel bakış → Çalışma saatleri → Düzenle** yoluyla haftanın her günü için açılış ve kapanış saatleri belirlenir. Kapalı günlerde **Açık** kutusu boş bırakılır. Saatler 15 dakikalık adımlarla seçilir. Açılış ve kapanış aynı gün içinde olmalı, aralarında en az 30 dakika bulunmalıdır.

Yeni saatlerin dışında kalan bir hekim vardiyası veya devam eden ya da yaklaşan aktif bir randevu varsa sistem çakışmayı gösterir ve haftalık planı değiştirmez. Kaydedilen saatler klinik sitesinde ve hekimlerin çalışma planlarında kullanılır.

![Yönetici ekranında kliniğin haftalık açılış ve kapanış saatleri](docs/images/clinic-hours.png)

### Üye · Hayvan profili ve fotoğrafı

Üye, **Hayvanlarım → Yeni hayvan** veya **Düzenle** ekranında isteğe bağlı bir fotoğraf seçebilir. Kaydetmeden önce önizlemeyi görebilir. Fotoğrafı değiştirmek için yeni dosya seçmek, silmek için **Mevcut fotoğrafı kaldır** kutusunu işaretleyip kaydetmek yeterlidir. Diğer bilgileri düzenlemek fotoğrafı değiştirmez.

![Zeytin’in fotoğrafı, profil bilgileri ve aşı geçmişi](docs/images/pet-photo.png)

[PetPhotoProcessor](VetClinic/Services/PetPhotoProcessor.cs) dosya içeriğini SkiaSharp ile doğrular. JPG, PNG ve WebP kabul edilir. Dosya boyutu 5 MB, çözünürlük 20 megapiksel ve her kenar 8192 piksel ile sınırlıdır. Fotoğraf yönü düzeltilip en uzun kenarı en fazla 800 piksel olacak şekilde JPEG olarak yeniden kodlanır.

İlk çalıştırmada `AddPetPhotos` migration'ı mevcut hayvan kayıtlarını değiştirmeden `PetPhotos` tablosunu ekler. Görsel yalnızca hayvanın sahibine `GET /Pets/Photo/{id}` üzerinden sunulur. Kayıt yoksa veya başka bir üyeye aitse yanıt HTTP 404 olur. Hayvan silindiğinde bağlı fotoğraf da silinir.

### Üye · Gün ve saat seçimi

Seçilen hizmete, hekime ve güne göre uygun saatler sayfa yenilenmeden güncellenir. Görselde 21 Aralık için yarım saatlik genel muayenenin başlangıç saatleri yer alıyor.

![Gün seçimi, boş saatler ve hizmet özeti](docs/images/booking.png)

### Üye · Randevu takibi

![Üyenin yaklaşan randevuları, ücretleri ve onay durumları](docs/images/member.png)

### Randevu düzenleme

Üye, başlamamış ve durumu **Bekliyor** veya **Onaylandı** olan bir randevuda **Düzenle** bağlantısını seçer. Form mevcut bilgilerle açılır. Hayvan, hizmet, hekim, tarih, saat ve hekime iletilecek not değiştirilebilir.

![Pamuk için kayıtlı hizmet, hekim ve gün bilgilerinin düzenlenmesi](docs/images/edit.png)

Sistem uygun saatleri hesaplarken düzenlenen kaydı dışarıda bırakır. Diğer randevularla hem hekim hem de hayvan açısından çakışma olup olmadığını kayıt sırasında yeniden denetler. Çakışma varsa eski kayıt korunur. Başarılı güncellemede randevu numarası değişmez, hizmetin güncel ücreti ve süresi uygulanır, talep tekrar **Bekliyor** durumuna geçer.

### İptal ve kalıcı silme

**İptal et** saati serbest bırakır ve kaydı geçmişte tutar. Üye, iptal edilen veya reddedilen bir talebi **Sil → Kalıcı olarak sil** adımlarıyla veritabanından kaldırabilir. Aktif randevular, tamamlanan muayeneler ve muayene notu bulunan kayıtlar bu işlemle silinemez.

![Silme onayında hayvan, hizmet, tarih ve saat bilgileri](docs/images/delete.png)

Deneme veritabanında Pamuk’un onaylı randevusunu 18 Aralık 09.00’dan 21 Aralık 11.00’e taşıdım. Aynı kayıt yeniden onaya gönderildi. İptalden sonra silme penceresini kapattığımda kayıt korundu. Silmeyi onayladığımda kayıt veritabanından kaldırıldı. Başka bir üyeye ait randevuyu düzenleme ve silme istekleri HTTP 404 ile sonuçlandı.

### Veteriner hekim · Gelen talepler

![Hekimin onay bekleyen randevuları ve durum filtreleri](docs/images/vet.png)

## REST API

İstekler Identity oturum çerezini kullanır. Oturum yoksa `401`, rol uygun değilse `403` döner.

| Yöntem | Yol | Rol | İşlev |
|---|---|---|---|
| GET | `/api/reports/services?from=2026-12-01&to=2026-12-31` | Admin | Hizmet bazında randevu sayısı ve ciro |
| GET | `/api/appointments` | Üye | Oturumdaki üyenin randevuları |
| GET | `/api/appointments/6` | Üye | Tek randevu. Başka üyeye aitse veya bulunamazsa 404 |
| GET | `/api/appointments/csrf` | Üye | Aynı oturumda POST için kullanılacak doğrulama belirteci |
| POST | `/api/appointments` | Üye | Randevu talebi oluşturma |

### Hizmet raporu

Yönetim panelinde **Genel bakış** sayfası raporu API üzerinden getirir. LINQ sorgusu randevu başlangıç tarihini iki sınır günü dahil süzer ve hizmete göre gruplar. Toplam tüm durumları içerir. Ciro yalnızca tamamlanmış randevuların rezervasyon anındaki ücretlerini içerir. Tarih eksik veya aralık ters ise `400`, kayıt yoksa `200` ve `[]` döner.

Örnek istek `GET /api/reports/services?from=2026-12-01&to=2026-12-31` ve örnek `200 OK` yanıtı

```json
[{"serviceId":1,"serviceName":"Genel Muayene","total":3,"completed":2,"revenue":1500}]
```

### Randevu talebi

Üye girişi yaptıktan sonra `GET /api/appointments/csrf` yanıtındaki `token` alanını `RequestVerificationToken` başlığında gönderin. Çerezleri koruyun. `POST /api/appointments` için `Content-Type: application/json` kullanın. Kimlikleri kendi kayıtlarınızdan, saati Türkiye yerel saatiyle uygun bir gelecek tarihten seçin.

```json
{"petId":1,"serviceId":1,"veterinarianId":2,"startTime":"2026-12-21T09:00","ownerNote":"Kontrol"}
```

Başarılı istekte `201 Created` ve `Location` başlığında yeni randevunun adresi döner. Örnek yanıt `{"id":6,"status":0}` içindeki 0, Bekliyor durumudur. Geçersiz veri veya dolu saat için `400`, üyeye ait olmayan hayvan için `404` döner.

## MCP ile asistan bağlantısı

1. Uygulamayı HTTPS ile başlatın. Üye hesabıyla giriş yapıp **Randevularım → Asistan bağlantısı** sayfasını açın.
2. **Erişim anahtarı oluştur** düğmesine basın. MCP istemcisinde Streamable HTTP seçin. **Kopyala** düğmeleriyle sunucu adresini ve erişim anahtarını istemcinin ilgili alanlarına aktarın.
3. Araç listesini yenileyin. Örneğin “Hayvanlarımın sonraki aşı tarihlerini göster” veya “Yaklaşan randevularımı listele” diye sorun.

| Araç | İşlev |
| --- | --- |
| `list_my_pets` | Üyenin hayvanlarını, aşı sayılarını ve sonraki doz tarihlerini getirir. |
| `list_my_appointments` | Üyenin randevularını listeler. `upcomingOnly=true` ile yaklaşan aktif randevulara daraltılır. |
| `cancel_my_appointment` | `appointmentId` ile belirtilen uygun randevuyu yalnızca `confirmed=true` gönderildiğinde iptal eder. |

Araçlar üye kimliğini doğrulanmış anahtardan alır ve MVC ile aynı servisleri kullanır. Anahtar 30 dakika geçerlidir ve oturum kapatıldığında da süresi dolana kadar kullanılabilir.

## MCP deneyleri

15 Aralık 2026 tarihinde Codex CLI ile yerel PatiCare sunucusuna bağlandım. [ClinicTools](VetClinic/Mcp/ClinicTools.cs) sınıfındaki üç aracı aynı üye hesabıyla denedim. İlk iki deneyde kayıtları okudum. Son deneyde bir randevuyu iptal edip veritabanındaki sonucu kontrol ettim.

### 1. Hayvanlar ve aşı tarihleri

**Araç** `list_my_pets`

> PatiCare MCP araçlarını kullanarak kayıtlı evcil hayvanlarımı ve yaklaşan aşı tarihlerini göster.

Atlas, Fındık ve Zeytin listelendi. Atlas’ın bir sonraki aşı tarihi 29 Aralık 2026, Zeytin’in ise 9 Ocak 2027 olarak göründü. Fındık için kayıtlı aşı tarihi yoktu. Bu tarihler aşı kartındaki sonraki doz bilgileridir.

![Codex ile üyenin üç hayvanının ve sonraki aşı tarihlerinin sorgulanması](docs/images/mcp-pets.png)

### 2. Yaklaşan randevular

**Araç** `list_my_appointments`

> PatiCare MCP araçlarını kullanarak yaklaşan randevularımı tarih, saat, veteriner hekim ve hizmet bilgileriyle tablo halinde göster.

Üç randevudan biri onaylanmıştı, ikisi onay bekliyordu. Toplam ücret 3.800 TL idi. İptal deneyi için Zeytin’in 22 Aralık saat 13.45’teki kontrol muayenesini seçtim.

![İptal öncesinde Zeytin ve Atlas için listelenen üç randevu](docs/images/mcp-appointments.png)

### 3. Onaylı iptal ve veritabanı kontrolü

**Araç** `cancel_my_appointment` · **Parametreler** `{"appointmentId":2636,"confirmed":true}`

> Zeytin için 22 Aralık 2026 saat 13:45'teki randevumu iptal etmek istiyorum. Önce randevu bilgilerini göster ve onayımı bekle.

Asistan önce 2636 numaralı randevunun ayrıntılarını gösterdi. “Evet, iptal işlemini onaylıyorum.” yanıtımdan sonra iptal gerçekleşti. Sunucu, onay parametresi eksikse veya randevu başka bir üyeye aitse işlemi reddeder.

![Zeytin’in randevusu için onay sorusu, kullanıcı yanıtı ve iptal sonucu](docs/images/mcp-cancel.png)

İşlemden sonra SQLite’taki `Appointments` tablosunu kontrol ettim. Yalnızca Zeytin’in randevu durumu değişti.

| Randevu no | Hayvan | Tarih ve saat | Önce | Sonra |
|---|---|---|---|---|
| 2636 | Zeytin | 22.12.2026 13.45 | Bekliyor (0) | İptal edildi (4) |
| 2638 | Atlas | 24.12.2026 16.15 | Onaylandı (1) | Onaylandı (1) |
| 2637 | Atlas | 25.12.2026 17.30 | Bekliyor (0) | Bekliyor (0) |

### Yetki ve hata kontrolleri

Aşağıdaki kontroller ayrı bir test veritabanında yapıldı.

| Deneme | Gözlenen sonuç |
|---|---|
| Anahtarsız veya geçersiz anahtarla MCP isteği | HTTP 401 |
| Aynı veritabanında başka bir hesaba ait hayvan ve randevu varken listeleme | Yalnızca oturumdaki üyeye ait kayıtlar döndü. |
| Başka bir hesaba ait randevuyu iptal etme | “Randevu bulunamadı.” yanıtı döndü. Kayıt değişmedi. |
| Kendi randevusunu `confirmed=false` ile iptal etme | İşlem reddedildi. |
| Aynı randevuyu `confirmed=true` ile iptal etme | Durum `İptal edildi` olarak kaydedildi. |
