# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci Numarası** | G231210562 |
| **Adı Soyadı** | Salahelden Abo Hashem |
| **Ders Grubu** | 2. Öğretim A |
| **GitHub** | https://github.com/abohashem9639/vet-clinic |

Sakarya Üniversitesi — Web Programlama Dersi Proje Ödevi (2026-2027 Güz Dönemi)

## Proje Hakkında

Bu proje, ASP.NET Core MVC kullanılarak geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir. Sistem;

- kliniğin sunduğu hizmetleri (muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım vb.), bu hizmetlerin süre ve ücretlerini,
- veteriner hekimleri, uzmanlık alanlarını ve müsaitlik saatlerini,
- hayvan sahiplerini ve evcil hayvanlarını, muayene notlarını ve aşı geçmişlerini,
- çakışma kontrollü ve onay mekanizmalı randevuları

yönetir. Ayrıca uygulama, kendi işlevlerini bir yapay zekâ asistanının çağırabileceği araçlar olarak sunan bir **MCP (Model Context Protocol)** sunucusu içerir.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration), LINQ
- SQLite
- ASP.NET Core Identity (Admin, Veteriner, Üye rolleri)
- REST API (DTO tabanlı)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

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
2. **Erişim anahtarı oluştur** düğmesine basın. Kendi bilgisayarınızda çalışan, güvendiğiniz bir MCP istemcisinde Streamable HTTP seçin. Sayfada gösterilen `/mcp` adresini ve Bearer anahtarını girin.
3. Araç listesini yenileyin. Örneğin “Hayvanlarımın sonraki aşı tarihlerini göster” veya “Yaklaşan randevularımı listele” diye sorun.

| Araç | İşlev |
| --- | --- |
| `list_my_pets` | Üyenin hayvanlarını, aşı sayılarını ve sonraki doz tarihlerini getirir. |
| `list_my_appointments` | Üyenin randevularını listeler. `upcomingOnly=true` ile yaklaşan aktif randevulara daraltılır. |
| `cancel_my_appointment` | `appointmentId` ile belirtilen uygun randevuyu yalnızca `confirmed=true` gönderildiğinde iptal eder. |

Araçlar üye kimliğini doğrulanmış anahtardan alır ve MVC ile aynı servisleri kullanır. Anahtar 30 dakika geçerlidir ve oturum kapatıldığında da süresi dolana kadar kullanılabilir. İptal yetkisi verdiği için anahtarı sohbete, ekran görüntüsüne veya depoya eklemeyin. İstemcide iptal aracı için her çağrıda kullanıcı onayı isteyin.
