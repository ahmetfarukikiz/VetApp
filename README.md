# VetApp — İkizler Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Bilgi | Detay |
| :--- | :--- |
| **Proje Başlığı** | VetApp — İkizler Veteriner Kliniği Randevu ve Hasta Takip Sistemi |
| **Öğrenci Numarası** | B241210040 |
| **Adı Soyadı** | Ahmet Faruk İkiz |
| **Ders Grubu** | 1. Öğretim A Grubu |
| **GitHub Deposu** | https://github.com/ahmetfarukikiz/VetApp |

---

## 1. Proje Hakkında

**VetApp (İkizler Veteriner Kliniği)**, ASP.NET Core MVC (**.NET 10 LTS**) ve **PostgreSQL** kullanılarak geliştirilmiş, çok rollü bir veteriner kliniği randevu, hasta, muayene ve aşı takip sistemidir.

Uygulama; hayvan sahiplerinin evcil dostlarını (tür, ırk, doğum tarihi, kilo, fotoğraf) yönetmesini, aşı takvimlerini izlemesini, kliniğin çalışma saatleri ve hekim müsaitliğine göre çakışmasız randevu almasını sağlar. Veteriner hekimler kendilerine gelen randevuları onaylayıp reddedebilir, muayene notu girebilir ve aşı kayıtları üzerinde tam CRUD işlemi yapabilir. Yöneticiler ise klinik saatlerini, hizmet kataloğunu, veteriner ve üye hesaplarını yönetir; tamamlanan randevular üzerinden Net Ciro ve hekim performans raporlarını takip eder.

Ayrıca uygulama, standart **REST API (Minimal API + OpenAPI/Scalar)** uçlarının yanında, resmî **`ModelContextProtocol.AspNetCore`** paketi ile geliştirilmiş ve **Bearer Kişisel Erişim Anahtarı (PAT)** ile korunan bir **MCP (Model Context Protocol) sunucusu (`/mcp`)** içerir. Bu sayede dış yapay zekâ asistanları (Claude Desktop, VS Code, MCP Inspector vb.) doğrudan uygulamanın iş kuralları üzerinden hayvan sahibinin verilerini sorgulayabilir ve randevu oluşturabilir.

---

## 2. Kullanılan Teknolojiler ve Mimari

### Teknoloji Yığını
* **Backend:** ASP.NET Core MVC & Minimal API (.NET 10 LTS), C# (`record` DTO'lar, `DateOnly` / `TimeOnly`)
* **Veritabanı & ORM:** PostgreSQL, Entity Framework Core (`Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4`, `EF Core 10.0.15`), Code First Migrations, LINQ
* **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (`Admin`, `Veterinarian`, `Member`), özel **Bearer PAT (`PatBearer`)** kimlik doğrulama şeması (SHA-256 hash)
* **API Dokümantasyonu:** `Microsoft.AspNetCore.OpenApi` (`/openapi/v1.json`) & `Scalar.AspNetCore` (`/scalar/v1`)
* **Yapay Zekâ / MCP Sunucusu:** `ModelContextProtocol.AspNetCore 2.5.0` (Stateless Streamable HTTP `/mcp`)
* **Frontend:** Bootstrap 5, Bootstrap Icons 1.11, Google Fonts (`Plus Jakarta Sans` & `Inter`), AOS, HTML5, CSS3, JavaScript, jQuery & jQuery Validation

### Mimari Yaklaşım
Proje gereksiz soyutlama katmanları olmadan sade, okunabilir ve tek sorumluluklu bir katmanlama izler:

```mermaid
flowchart TD
    subgraph EntryPoints["Giriş Noktaları"]
        MVC["MVC Controllers\n(Views · Areas/Admin · Areas/Vet · Cookie Auth)"]
        API["Minimal API Endpoints\n(/api/... · TypedResults · DTO)"]
        MCP["MCP Sunucusu\n(/mcp · Stateless HTTP · Bearer PAT)"]
    end

    subgraph BusinessLayer["İş Mantığı Katmanı (Services/)"]
        SVC["AppointmentService · PetService · VaccinationService\nPublicVetService · ServiceCatalogService · ClinicSettingsService\nVeterinarianAdminService · MemberAdminService · VetProfileService\nReportService · TokenService · UserDeactivationService · FileUploadService"]
    end

    subgraph DataLayer["Veri Katmanı"]
        DB["ApplicationDbContext\n(IdentityDbContext + EF Core)"]
        PG[("PostgreSQL")]
    end

    MVC --> SVC
    API --> SVC
    MCP --> SVC
    SVC --> DB
    DB --> PG
```

* **Tek İş Kuralı Merkezi:** Randevu çakışma kontrolü, tür–hizmet uyumluluğu, zaman dilimi (`ClinicTimeHelper` — Türkiye UTC+3), sahiplik (IDOR) kontrolleri, Net Ciro hesabı ve Soft Delete mantığı yalnızca `Services/` katmanında yazılmıştır. MVC, REST API ve MCP araçları aynı servisleri kullanır.
* **Areas Ayrımı:** `Areas/Admin` ve `Areas/Vet` panelleri rol sınırlarını ayırır; tüm paneller ortak `~/Views/Shared/_Layout.cshtml` ve masaüstünde varsayılan açık gelen rol bazlı sol menüyü paylaşır.

---

## 3. Rol Bazlı Yetki Matrisi ve Temel İş Kuralları

| Özellik / Modül | Ziyaretçi | Üye (`Member`) | Veteriner (`Veterinarian`) | Admin (`Admin`) |
| :--- | :---: | :---: | :---: | :---: |
| Ana Sayfa, Klinik Bilgileri & Veteriner Arama (LINQ) | ✅ | ✅ | ✅ | ✅ |
| Üye Kaydı (`Member`) | ✅ | — | — | — |
| Profil Düzenleme, Şifre Değiştirme & Hesap Silme | ❌ | ✅ | Kısıtlı (silme yok) | — |
| Evcil Hayvanlar CRUD (Yalnızca kendi hayvanları) | ❌ | ✅ | Görüntüleme | Görüntüleme |
| Aşı Kayıtları CRUD | ❌ | Salt-Okunur (kendi hayvanı) | **✅ Tam CRUD** | Salt-Okunur |
| Randevu Alma & Başlamadan Önce İptal | ❌ | ✅ | ❌ | İptal edebilir |
| Randevu Onay / Red | ❌ | ❌ | ✅ (Kendine gelen) | ✅ (Tümü) |
| Randevu Tamamlama (Muayene Notu) & Gelmedi İşaretleme | ❌ | Okuma | ✅ (Kendine gelen) | Okuma |
| MCP Kişisel Erişim Anahtarı (PAT) & `/mcp` Erişimi | ❌ | ✅ | ❌ | ❌ |
| Klinik Saatleri, Hizmet Kataloğu, Veteriner & Üye Yönetimi | ❌ | ❌ | ❌ | ✅ |
| Net Ciro, Hizmet Payı ve Hekim Performans Raporları | ❌ | ❌ | ❌ | ✅ |

### Öne Çıkan İş ve Güvenlik Kuralları
* **3NF Kataloglar & Tür–Hizmet Uyumu:** Uzmanlık alanları (`Specialty`) ve hayvan türleri (`Species`) sabit referans tablolarında tutulur. Bir hizmete hedef tür atanmışsa (ör. *Papağan Sağlık Kontrolü → Papağan, Kuş*) farklı türdeki bir hayvan (ör. Kedi) o hizmeti hem arayüzde hem sunucu/API/MCP tarafında alamaz; hedef tür boşsa hizmet tüm türler için geçerlidir.
* **Çakışma ve Zaman Doğrulaması:** Randevu oluşturulurken klinik çalışma saati, veteriner müsaitliği, hizmet süresi, veteriner çakışması ve aynı hayvanın çakışan randevusu kontrol edilir. Veteriner saati gelmemiş randevuyu tamamlayamaz, bitiş saati geçmemiş randevuyu *Gelmedi* olarak işaretleyemez; başlangıç saati geçmiş onay bekleyen randevular otomatik iptal edilir.
* **Net Ciro Kuralı:** Klinik Net Cirosu yalnızca **Tamamlandı (`Completed`)** durumundaki randevuların kayıt anındaki sabitlenmiş ücreti (`PriceAtBooking`) üzerinden hesaplanır; iptal, red ve gelmedi kayıtları ciroya katılmaz.
* **Soft Delete & Güvenlik:** Hesap silindiğinde (`UserDeactivationService`) kullanıcı pasife alınır, kilitlenir (`LockoutEnd = MaxValue`), aynı e-postayla yeniden kayıt açılabilmesi için e-posta anonimleştirilir (`deleted_<id>_<email>`), aktif tarayıcı oturumu düşürülür, gelecekteki aktif randevular iptal edilir ve tüm MCP PAT anahtarları anında geçersiz kılınır.
* **Güvenlik Sertleştirmeleri:** Tüm POST formlarında Anti-Forgery (CSRF) koruması, sıkı sahiplik (IDOR) denetimi, fotoğraf yüklemelerinde gerçek **JPEG/PNG/WEBP magic-byte** doğrulaması ve path traversal engeli uygulanmıştır.

---

## 4. Veritabanı Modeli (ER Diyagramı)

![Veritabanı ER Diyagramı](docs/diagrams/er-diagram.png)

### Ara Tablolarla Birlikte Detaylı ER Diyagramı (Mermaid)

```mermaid
erDiagram
    ApplicationUser ||--o| VeterinarianProfile : "has (if Vet)"
    ApplicationUser ||--o{ Pet : "owns"
    ApplicationUser ||--o{ Appointment : "books"
    ApplicationUser ||--o{ VaccinationRecord : "records (if Vet)"
    ApplicationUser ||--o{ PersonalAccessToken : "owns tokens"

    Clinic ||--o{ ClinicWorkingHour : "has 7-day schedule"

    VeterinarianProfile ||--o{ VeterinarianAvailability : "has 7-day slots"
    VeterinarianProfile ||--o{ Appointment : "assigned to"

    VeterinarianProfile ||--o{ VeterinarianSpecialties : "has"
    Specialty ||--o{ VeterinarianSpecialties : "assigned in"

    VeterinarianProfile ||--o{ VeterinarianServices : "performs"
    ClinicServiceItem ||--o{ VeterinarianServices : "performed by"

    ClinicServiceItem ||--o{ ServiceSpecies : "targets"
    Species ||--o{ ServiceSpecies : "eligible in"

    ClinicServiceItem ||--o{ Appointment : "booked for"

    Species ||--o{ Pet : "classifies"
    Pet ||--o{ VaccinationRecord : "has vaccines"
    Pet ||--o{ Appointment : "subject of"

    ApplicationUser {
        string Id PK
        string FullName
        string Email UK
        string PhoneNumber
        string ProfilePhotoPath
        bool IsActive
        datetime CreatedAtUtc
    }

    PersonalAccessToken {
        int Id PK
        string UserId FK
        string Name
        string TokenHash UK
        string TokenPrefix
        datetime CreatedAtUtc
        datetime LastUsedAtUtc
        bool IsRevoked
    }

    Clinic {
        int Id PK
        string Name
        string Description
        string Address
        string Phone
        string Email
    }

    ClinicWorkingHour {
        int Id PK
        int ClinicId FK
        int DayOfWeek
        time OpenTime
        time CloseTime
        bool IsOpen
    }

    Specialty {
        int Id PK
        string Name UK
    }

    Species {
        int Id PK
        string Name UK
    }

    ClinicServiceItem {
        int Id PK
        string Name
        string Description
        int DurationMinutes
        decimal Price
        bool IsActive
    }

    VeterinarianProfile {
        int Id PK
        string UserId FK
        string Bio
    }

    VeterinarianSpecialties {
        int SpecialtiesId PK, FK
        int VeterinariansId PK, FK
    }

    VeterinarianServices {
        int ServicesId PK, FK
        int VeterinariansId PK, FK
    }

    ServiceSpecies {
        int ServicesId PK, FK
        int TargetSpeciesId PK, FK
    }

    VeterinarianAvailability {
        int Id PK
        int VeterinarianProfileId FK
        int DayOfWeek
        time StartTime
        time EndTime
        bool IsAvailable
    }

    Pet {
        int Id PK
        string OwnerId FK
        int SpeciesId FK
        string Name
        string Breed
        date BirthDate
        decimal WeightKg
        string PhotoPath
        bool IsActive
    }

    VaccinationRecord {
        int Id PK
        int PetId FK
        string VaccineName
        date AdministeredDate
        date NextDueDate
        string Notes
        string RecordedByUserId FK
    }

    Appointment {
        int Id PK
        int PetId FK
        string OwnerId FK
        int VeterinarianProfileId FK
        int ServiceId FK
        date AppointmentDate
        time StartTime
        time EndTime
        int DurationMinutesAtBooking
        decimal PriceAtBooking
        int Status
        string OwnerNotes
        string ExaminationNotes
        string StatusReason
        datetime CreatedAtUtc
        datetime UpdatedAtUtc
    }
```

### Temel Tablolar
* **`AspNetUsers` (`ApplicationUser`):** Tüm rollerin ortak kullanıcı hesabı (`FullName`, `IsActive`, `ProfilePhotoPath`, `CreatedAtUtc`).
* **`Clinics` & `ClinicWorkingHours`:** Kliniğin iletişim bilgileri ve haftanın 7 günü için açık/kapalı + açılış/kapanış saatleri.
* **`Specialties` & `Species`:** Sabit uzmanlık (9 kayıt) ve hayvan türü (8 kayıt) katalogları.
* **`ClinicServices` & `ServiceSpecies`:** Hizmet adı, süresi, ücreti, aktiflik durumu ve hedef hayvan türleri (Many-to-Many).
* **`VeterinarianProfiles`, `VeterinarianSpecialties`, `VeterinarianServices`, `VeterinarianAvailabilities`:** Hekim biyografisi, uzmanlıkları, verebildiği hizmetler ve klinik saatleriyle sınırlı 7 günlük müsaitlik takvimi.
* **`Pets` & `VaccinationRecords`:** Hayvan sahibine bağlı evcil hayvanlar ve yalnızca veterinerlerin yönetebildiği aşı kayıtları (`AdministeredDate`, `NextDueDate`, `RecordedByUserId`).
* **`Appointments`:** Randevu tarih/saat aralığı, kayıt anındaki süre ve ücret anlık görüntüsü (`DurationMinutesAtBooking`, `PriceAtBooking`), 6 durumlu yaşam döngüsü (`Pending`, `Approved`, `Completed`, `Rejected`, `Cancelled`, `NoShow`) ve muayene notu.
* **`PersonalAccessTokens`:** MCP sunucusu için SHA-256 hashli erişim anahtarları (`TokenHash`, `TokenPrefix`, `LastUsedAtUtc`, `IsRevoked`).

### Randevu Yaşam Döngüsü (Durum Diyagramı)

```mermaid
stateDiagram-v2
    [*] --> Pending : Üye randevu oluşturur

    Pending --> Approved : Admin / Veteriner onaylar (StartTime > şimdi)
    Pending --> Rejected : Admin / Veteriner reddeder
    Pending --> Cancelled : Üye/Admin iptal eder veya StartTime geçer

    Approved --> Completed : Veteriner muayene notu girer (StartTime ≤ şimdi)
    Approved --> NoShow : Veteriner "Gelmedi" işaretler (EndTime ≤ şimdi)
    Approved --> Cancelled : Üye/Admin iptal eder (StartTime > şimdi)

    Completed --> [*] : Net Ciroya dahil edilir
    NoShow --> [*] : Ciroya dahil edilmez
    Rejected --> [*]
    Cancelled --> [*]
```

---

## 5. Uygulama Ekran Görüntüleri

### Herkese Açık Sayfalar ve Kimlik Doğrulama

#### Ana Sayfa (Klinik Tanıtımı, Hizmetler ve Çalışma Saatleri)
![Ana Sayfa](docs/screenshots/localhost_7138.png)

#### Veteriner Hekimler Listesi ve Çoklu LINQ Filtreleme (`/Vets`)
![Veteriner Hekimler Listesi](docs/screenshots/localhost_7138_Vets.png)

#### Giriş Yap (`/Account/Login`) ve Üye Kaydı (`/Account/Register`)
![Giriş Ekranı](docs/screenshots/localhost_7138_Account_Login.png)
![Kayıt Ekranı](docs/screenshots/localhost_7138_Account_Register.png)

---

### Üye (Hayvan Sahibi) Paneli

#### Evcil Hayvan Detayı & Aşı Geçmişi (`/Pets/Details/1`)
![Evcil Hayvan Detayı ve Aşı Geçmişi](docs/screenshots/localhost_7138_Pets_Details_1.png)

#### Yeni Randevu Alma — Yaklaşan Uygun Günler & Canlı Saat Seçici (`/Appointments/Create`)
![Yeni Randevu Alma](docs/screenshots/localhost_7138_Appointments_Create_petId=1.png)

#### Randevularım — Aktif & Geçmiş Randevular (`/Appointments`)
![Üye Randevularım](docs/screenshots/localhost_7138_Appointments.png)

#### MCP Kişisel Erişim Anahtarı Yönetimi (`/Tokens`)
![MCP Erişim Anahtarları](docs/screenshots/localhost_7138_Tokens.png)

---

### Veteriner Hekim Paneli (`Areas/Vet`)

#### Veteriner Randevu Yönetimi (`/Vet/Appointments`)
![Veteriner Randevu Yönetimi](docs/screenshots/localhost_7138_Vet_Appointments.png)

#### Veteriner Hastalar & Aşı Yönetimi (`/Vet/Vaccinations`)
![Veteriner Hastalar ve Aşı Yönetimi](docs/screenshots/localhost_7138_Vet_Vaccinations.png)

---

### Yönetici Paneli (`Areas/Admin`)

#### Yönetim Merkezi & Klinik Net Ciro Raporu (`/Admin`)
![Admin Yönetim Merkezi ve Net Ciro Raporu](docs/screenshots/localhost_7138_Admin.png)

#### Klinik Bilgileri & 7 Günlük Çalışma Saatleri (`/Admin/Clinic`)
![Admin Klinik Ayarları](docs/screenshots/localhost_7138_Admin_Clinic.png)

#### Hizmet Kataloğu (`/Admin/ServiceCatalog`)
![Admin Hizmet Kataloğu](docs/screenshots/localhost_7138_Admin_ServiceCatalog.png)

#### Veteriner Hekim Yönetimi (`/Admin/Vets`) ve Üye Yönetimi (`/Admin/Members`)
![Admin Veteriner Yönetimi](docs/screenshots/localhost_7138_Admin_Vets.png)
![Admin Üye Yönetimi](docs/screenshots/localhost_7138_Admin_Members.png)

#### Tüm Randevular (`/Admin/Appointments`)
![Admin Tüm Randevular](docs/screenshots/localhost_7138_Admin_Appointments.png)

---

## 6. REST API (Minimal API) Uçları ve Örnek İstek / Cevaplar

REST API katmanı ASP.NET Core **Minimal API**, `TypedResults` ve C# `record` DTO'ları ile geliştirilmiştir. Geliştirme ortamında `/openapi/v1.json` şeması ve `/scalar/v1` etkileşimli test arayüzü sunulur. `/api` yollarında oturum yoksa `302` yönlendirme yerine gerçek `401 Unauthorized` / `403 Forbidden` HTTP durum kodları döndürülür.

| Metot & Adres | Yetki | HTTP Durum Kodları | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET /api/vets?search=&specialtyId=&serviceId=&dayOfWeek=&time=` | Herkese Açık | `200` | Ad, uzmanlık, hizmet, gün ve saate göre LINQ ile aktif veteriner filtreleme |
| `GET /api/appointments/available-slots?serviceId=&date=&vetId=` | Oturum Gerekli | `200`, `400`, `401` | Seçilen hizmet ve tarih için uygun veteriner ve boş saat dilimleri (Randevu ekranı bu ucu jQuery AJAX ile tüketir) |
| `POST /api/appointments` | Yalnızca `Member` | `201`, `400`, `401`, `403` | Üye adına `Pending` durumunda yeni randevu oluşturma |
| `GET /api/pets/{petId}/vaccinations` | Oturum + Sahiplik | `200`, `401`, `403`, `404` | Evcil hayvanın geçmiş, süresi geçmiş ve yaklaşan aşı raporu (başkasının hayvanında `403`) |
| `GET /api/reports/revenue?from=&to=` | Yalnızca `Admin` | `200`, `400`, `401`, `403` | Tarih aralıklı hizmet ve veteriner bazlı Net Ciro raporu |

#### Scalar Etkileşimli API Dokümantasyonu ve Canlı Testler (`/scalar/v1`)

* **Admin — Net Ciro Raporu (`GET /api/reports/revenue` → `200 OK`):**
![Scalar Admin Ciro Raporu](docs/screenshots/localhost_7138_scalar_v1_revenue_basarili_admin.png)

* **Üye (Kayra) — Kendi Hayvanının Aşı Takvimi (`GET /api/pets/1/vaccinations` → `200 OK`):**
![Scalar Üye Kendi Hayvanı Aşı Takvimi](docs/screenshots/localhost_7138_scalar_v1_kayra_kendi_hayvanina_basarili.png)

* **Üye (Kayra) — Başka Üyenin Hayvanına Erişim Denemesi (`GET /api/pets/3/vaccinations` → `403 Forbidden` IDOR Koruması):**
![Scalar IDOR 403 Forbidden](docs/screenshots/localhost_7138_scalar_v1_kayra_3_forbidden_baska_hayvana.png)

### Örnek İstek ve Cevaplar

#### 1) `GET /api/appointments/available-slots?serviceId=1&date=2026-12-26&vetId=1` → `200 OK`
```json
{
  "serviceId": 1,
  "serviceName": "Genel Muayene",
  "durationMinutes": 30,
  "price": 600.00,
  "date": "2026-12-26",
  "dayName": "Cumartesi",
  "clinicIsOpen": true,
  "message": null,
  "veterinarians": [
    {
      "veterinarianProfileId": 1,
      "veterinarianName": "Dr. İsmail İkiz",
      "slots": [
        { "startTime": "10:00", "endTime": "10:30" },
        { "startTime": "10:15", "endTime": "10:45" },
        { "startTime": "10:30", "endTime": "11:00" }
      ]
    }
  ]
}
```

#### 2) `POST /api/appointments` → `201 Created`
**İstek Gövdesi:**
```json
{
  "petId": 1,
  "serviceId": 1,
  "veterinarianProfileId": 1,
  "appointmentDate": "2026-12-26",
  "startTime": "11:00",
  "ownerNotes": "Genel kontrol ve yıllık değerlendirme"
}
```
**Yanıt (`201 Created`, `Location: /Appointments/Details/12`):**
```json
{
  "id": 12,
  "petId": 1,
  "serviceId": 1,
  "veterinarianProfileId": 1,
  "appointmentDate": "2026-12-26",
  "startTime": "11:00",
  "endTime": "11:30",
  "durationMinutesAtBooking": 30,
  "priceAtBooking": 600.00,
  "status": "Pending"
}
```
*(Aynı saatte ikinci kez istek gönderildiğinde **`400 Bad Request`** ile çakışma açıklaması döner: `{"error": "Dr. İsmail İkiz, 26.12.2026 tarihinde 11:00–11:30 arasında başka bir randevu nedeniyle müsait değil..."}`)*

---

## 7. Yapay Zekâ Entegrasyonu — MCP Sunucusu (`/mcp`)

Uygulama, **`ModelContextProtocol.AspNetCore 2.5.0`** paketi ile **Stateless Streamable HTTP** modunda çalışan bir MCP sunucusu (`/mcp`) barındırır.

* **Yetkilendirme:** Üye (`/Tokens` ekranından) kişisel bir Bearer PAT (`vetapp_...`) üretir. Anahtar yalnızca üretim anında bir kez gösterilir ve veritabanında **SHA-256 hash** olarak saklanır. `/mcp` ucu `PatBearer` şeması ve `Member` rolü gerektirir; tokensız veya iptal edilmiş anahtarla gelen her istek `401 Unauthorized` ile reddedilir.
* **Veri İzolasyonu:** Tüm araçlar `IHttpContextAccessor` üzerinden doğrulanmış kullanıcının kimliğini alır ve mevcut `Services/` katmanını çağırır; bir üye başka bir üyenin hayvanına veya randevusuna asla erişemez.

### Sunulan 6 MCP Aracı (`VetMcpTools`)

| Araç Adı | Tür | Parametreler | Açıklama |
| :--- | :---: | :--- | :--- |
| `hayvanlarim` | Okuma | — | Token sahibi üyenin kayıtlı aktif evcil hayvanlarını ve sonraki aşı özetlerini döner. |
| `hizmetler` | Okuma | — | Aktif klinik hizmetlerini (ID, süre, ücret, geçerli türler) listeler. |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih`, `veterinerId?` | Seçilen hizmet ve tarihteki boş hekim ve saat aralıklarını döner. |
| `asi_takvimi` | Okuma | `hayvanAdi` | Yalnızca üyenin kendi hayvanının geçmiş, süresi geçmiş ve yaklaşan aşılarını döner. |
| `randevularim` | Okuma | — | Üyenin aktif ve geçmiş randevularını (muayene notlarıyla birlikte) listeler. |
| `randevu_olustur` | **Yazma** | `hayvanId`, `hizmetId`, `veterinerId`, `tarih`, `saat`, `not?` | `Onay Bekliyor` durumunda randevu oluşturur; çakışma/kural ihlalinde Türkçe gerekçesini döner. |

### MCP Inspector Doğrulama Ekran Görüntüleri

#### `hayvanlarim` ve `hizmetler` Araçları
![MCP hayvanlarim](docs/screenshots/mcp-hayvanlarim.png)
![MCP hizmetler](docs/screenshots/mcp-hizmetler.png)

#### `uygun_saatler` ve `randevularim` Araçları
![MCP uygun_saatler](docs/screenshots/mcp-uygun-saatler.png)
![MCP randevularim](docs/screenshots/mcp-randevularim.png)

#### `asi_takvimi` Aracı (Başarılı Sorgu & Başka Üyenin Hayvanına Karşı IDOR Koruması)
![MCP asi_takvimi başarılı](docs/screenshots/mcp-asi.png)
![MCP asi_takvimi IDOR koruması](docs/screenshots/mcp-asi-hata.png)

#### `randevu_olustur` Yazma Aracı (Başarılı Randevu & Çakışma Koruması)
![MCP randevu_olustur başarılı](docs/screenshots/mcp-randevu-olustur.png)
![MCP randevu_olustur çakışma hatası](docs/screenshots/mcp-randevu-olustur-hata.png)

---

## 8. Kurulum ve Çalıştırma

### Gereksinimler
* **.NET 10 SDK**
* **PostgreSQL 16+**
* *(MCP Inspector testi için isteğe bağlı)* **Node.js 18+**

### 1. Veritabanı Bağlantısını Yapılandırın
Güvenlik gereği veritabanı parolası depoda tutulmaz. `src/VetApp/appsettings.Development.json` dosyasını oluşturun (veya `.NET User Secrets` kullanın):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=VetAppDb;Username=postgres;Password=SIFRENIZ"
  }
}
```

### 2. Migration Uygulayın ve Uygulamayı Başlatın
```bash
cd src/VetApp
dotnet ef database update
dotnet run --launch-profile https
```

Uygulama ilk açılışta `DbInitializer` ile rolleri, örnek kliniği, 9 uzmanlığı, 8 hayvan türünü, 8 hizmeti, 3 veterineri, 2 üyeyi, 4 evcil hayvanı, 6 aşı kaydını ve 11 örnek randevuyu otomatik olarak oluşturur.

* **Web Uygulaması:** `https://localhost:7138` (HTTP: `http://localhost:5012`)
* **Scalar REST API Arayüzü:** `https://localhost:7138/scalar/v1`
* **MCP Sunucusu:** `http://localhost:5012/mcp` (veya `https://localhost:7138/mcp`)

### 3. Varsayılan Test Hesapları

| Rol | E-posta | Şifre |
| :--- | :--- | :--- |
| **Admin** | `b241210040@sakarya.edu.tr` | `sau` |
| **Veteriner** | `vet.ismail@ikizvet.com` | `Vet123` |
| **Veteriner** | `vet.gokce@ikizvet.com` | `Vet123` |
| **Veteriner** | `vet.gokhan@ikizvet.com` | `Vet123` |
| **Üye** | `uye.kayra@member.com` | `Uye123` |
| **Üye** | `uye.levent@member.com` | `Uye123` |

### 4. MCP Inspector ile Test
```bash
npx @modelcontextprotocol/inspector
```
Açılan arayüzde **Transport Type:** `Streamable HTTP`, **URL:** `http://localhost:5012/mcp` ve **Custom Header:** `Authorization: Bearer <Üye Paneli /Tokens sayfasından üretilen anahtar>` bilgilerini girerek bağlanabilirsiniz.
