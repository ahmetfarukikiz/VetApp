using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using VetApp.Helpers;
using VetApp.Services;

namespace VetApp.Mcp;

[McpServerToolType]
public class VetMcpTools
{
    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly PetService _petService;
    private readonly ServiceCatalogService _serviceCatalogService;
    private readonly AppointmentService _appointmentService;
    private readonly VaccinationService _vaccinationService;

    public VetMcpTools(
        IHttpContextAccessor httpContextAccessor,
        PetService petService,
        ServiceCatalogService serviceCatalogService,
        AppointmentService appointmentService,
        VaccinationService vaccinationService)
    {
        _httpContextAccessor = httpContextAccessor;
        _petService = petService;
        _serviceCatalogService = serviceCatalogService;
        _appointmentService = appointmentService;
        _vaccinationService = vaccinationService;
    }

    private string? CurrentUserId =>
        _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

    [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
    [Description("Oturum sahibi üyenin kayıtlı aktif evcil hayvanlarını (ID, ad, tür, ırk, kilo ve sonraki aşı özetiyle) listeler.")]
    public async Task<string> GetMyPetsAsync()
    {
        var userId = CurrentUserId;
        if (string.IsNullOrEmpty(userId))
            return ToJson(new { basarili = false, hata = "Kullanıcı kimliği doğrulanamadı." });

        var pets = await _petService.GetMemberPetsAsync(userId);

        return ToJson(new
        {
            toplam = pets.Count,
            hayvanlar = pets.Select(p => new
            {
                id = p.Id,
                ad = p.Name,
                tur = p.Species,
                irk = p.Breed,
                dogumTarihi = p.BirthDate.ToString("yyyy-MM-dd"),
                kiloKg = p.WeightKg,
                asiKaydiSayisi = p.VaccinationCount,
                sonrakiAsiTarihi = p.NextVaccinationDueDate?.ToString("yyyy-MM-dd"),
                sonrakiAsiAdi = p.NextVaccineName,
                aktifRandevuSayisi = p.ActiveAppointmentCount
            })
        });
    }

    [McpServerTool(Name = "hizmetler", ReadOnly = true)]
    [Description("Klinikte sunulan aktif hizmetleri (ID, ad, süre, ücret ve geçerli hayvan türleriyle) listeler.")]
    public async Task<string> GetServicesAsync()
    {
        var allServices = await _serviceCatalogService.GetAllAsync();
        var activeServices = allServices.Where(s => s.IsActive).ToList();

        return ToJson(new
        {
            toplam = activeServices.Count,
            hizmetler = activeServices.Select(s => new
            {
                id = s.Id,
                ad = s.Name,
                aciklama = s.Description,
                sureDakika = s.DurationMinutes,
                ucretTl = s.Price,
                aktifVeterinerSayisi = s.VeterinarianCount,
                gecerliTurler = s.TargetSpeciesNames.Count > 0
                    ? s.TargetSpeciesNames
                    : ["Tüm Türler"]
            })
        });
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Seçilen hizmet ve tarih için uygun veteriner hekimleri ve boş randevu saat aralıklarını döner.")]
    public async Task<string> GetAvailableSlotsAsync(
        [Description("Hizmetin sayısal ID değeri (hizmetler aracından alınabilir)")] int hizmetId,
        [Description("Randevu tarihi (YYYY-AA-GG formatında, örn. 2026-12-26)")] string tarih,
        [Description("İsteğe bağlı: yalnızca belirli bir veteriner hekimin boş saatlerini getirmek için hekim ID değeri (tüm hekimler için 0 bırakın)")] int veterinerId = 0)
    {
        if (hizmetId <= 0)
            return ToJson(new { basarili = false, hata = "Geçerli bir hizmetId değeri belirtilmelidir." });

        if (!TryParseDate(tarih, out var parsedDate))
            return ToJson(new { basarili = false, hata = "Tarih formatı geçersiz. Örnek format: 2026-12-26." });

        int? vetFilter = veterinerId > 0 ? veterinerId : null;
        var result = await _appointmentService.GetAvailableSlotsReportAsync(hizmetId, parsedDate, vetFilter);
        if (!result.Succeeded)
            return ToJson(new { basarili = false, hata = result.ErrorMessage });

        return ToJson(result.Data!);
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Oturum sahibi üyenin adı belirtilen evcil hayvanının geçmiş, süresi geçmiş ve yaklaşan aşı takvimini döner.")]
    public async Task<string> GetVaccinationScheduleAsync(
        [Description("Aşı takvimi sorgulanacak evcil hayvanın adı (örn. Bonbon)")] string hayvanAdi)
    {
        var userId = CurrentUserId;
        if (string.IsNullOrEmpty(userId))
            return ToJson(new { basarili = false, hata = "Kullanıcı kimliği doğrulanamadı." });

        var query = hayvanAdi?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(query))
            return ToJson(new { basarili = false, hata = "Sorgulanacak evcil hayvan adı boş olamaz." });

        var myPets = await _petService.GetMemberPetsAsync(userId);
        if (myPets.Count == 0)
            return ToJson(new { basarili = false, hata = "Hesabınızda kayıtlı aktif evcil hayvan bulunmamaktadır." });

        var compareInfo = TurkishCulture.CompareInfo;
        var matched = myPets.FirstOrDefault(p =>
            compareInfo.Compare(p.Name, query, CompareOptions.IgnoreCase) == 0);

        if (matched is null)
        {
            var partialMatches = myPets
                .Where(p => compareInfo.IndexOf(p.Name, query, CompareOptions.IgnoreCase) >= 0)
                .ToList();

            if (partialMatches.Count == 1)
            {
                matched = partialMatches[0];
            }
            else if (partialMatches.Count > 1)
            {
                return ToJson(new
                {
                    basarili = false,
                    hata = $"'{query}' ifadesiyle eşleşen birden fazla hayvanınız var. Lütfen tam adını belirtin.",
                    eslesenHayvanlariniz = partialMatches.Select(p => p.Name)
                });
            }
        }

        if (matched is null)
        {
            return ToJson(new
            {
                basarili = false,
                hata = $"Hesabınızda '{query}' adında bir evcil hayvan bulunamadı.",
                kayitliHayvanlariniz = myPets.Select(p => p.Name)
            });
        }

        var (_, report) = await _vaccinationService.GetPetVaccinationReportForApiAsync(
            matched.Id,
            userId,
            canViewAllPets: false);

        if (report is null)
            return ToJson(new { basarili = false, hata = "Aşı takvimi bilgisi okunamadı." });

        return ToJson(report);
    }

    [McpServerTool(Name = "randevularim", ReadOnly = true)]
    [Description("Oturum sahibi üyenin yaklaşan aktif randevularını ve geçmiş randevularını (muayene notlarıyla birlikte) listeler.")]
    public async Task<string> GetMyAppointmentsAsync()
    {
        var userId = CurrentUserId;
        if (string.IsNullOrEmpty(userId))
            return ToJson(new { basarili = false, hata = "Kullanıcı kimliği doğrulanamadı." });

        var page = await _appointmentService.GetMemberAppointmentsAsync(userId);
        var today = ClinicTimeHelper.Today;
        var currentTime = ClinicTimeHelper.CurrentTime;

        object MapItem(Models.ViewModels.Appointments.MemberAppointmentListItemViewModel a) => new
        {
            id = a.Id,
            hayvanAdi = a.PetName,
            hayvanTuru = a.PetSpecies,
            hizmetAdi = a.ServiceName,
            veterinerAdi = a.VeterinarianName,
            tarih = a.AppointmentDate.ToString("yyyy-MM-dd"),
            baslangicSaati = a.StartTime.ToString("HH:mm"),
            bitisSaati = a.EndTime.ToString("HH:mm"),
            ucretTl = a.Price,
            durum = AppointmentStatusHelper.GetDisplayLabel(a.Status, a.AppointmentDate, a.StartTime, a.EndTime, today, currentTime),
            uyeNotu = a.OwnerNotes,
            muayeneNotu = a.ExaminationNotes,
            durumGerekcesi = a.StatusReason
        };

        return ToJson(new
        {
            aktifRandevuSayisi = page.ActiveAppointments.Count,
            gecmisRandevuSayisi = page.PastAppointments.Count,
            aktifRandevular = page.ActiveAppointments.Select(MapItem),
            gecmisRandevular = page.PastAppointments.Select(MapItem)
        });
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Oturum sahibi üye adına 'Onay Bekliyor' durumunda yeni randevu oluşturur. Çakışma, tür uyumsuzluğu veya çalışma saati dışında kalma durumunda gerekçesini açıklar.")]
    public async Task<string> CreateAppointmentAsync(
        [Description("Evcil hayvanın sayısal ID değeri (hayvanlarim aracından alınabilir)")] int hayvanId,
        [Description("Hizmetin sayısal ID değeri (hizmetler aracından alınabilir)")] int hizmetId,
        [Description("Veteriner hekimin sayısal ID değeri (uygun_saatler aracından alınabilir)")] int veterinerId,
        [Description("Randevu tarihi (YYYY-AA-GG formatında, örn. 2026-12-26)")] string tarih,
        [Description("Randevu başlangıç saati (SS:dd formatında, örn. 11:00)")] string saat,
        [Description("İsteğe bağlı: hekime iletmek istediğiniz kısa not (en fazla 500 karakter, boş bırakılabilir)")] string not = "")
    {
        var userId = CurrentUserId;
        if (string.IsNullOrEmpty(userId))
            return ToJson(new { basarili = false, hata = "Kullanıcı kimliği doğrulanamadı." });

        if (!TryParseDate(tarih, out var parsedDate))
            return ToJson(new { basarili = false, hata = "Tarih formatı geçersiz. Örnek format: 2026-12-26." });

        if (!TryParseTime(saat, out var parsedTime))
            return ToJson(new { basarili = false, hata = "Saat formatı geçersiz. Örnek format: 11:00." });

        var createResult = await _appointmentService.CreateAppointmentAsync(
            userId,
            hayvanId,
            hizmetId,
            veterinerId,
            parsedDate,
            parsedTime,
            not);

        if (!createResult.Succeeded)
            return ToJson(new { basarili = false, hata = createResult.ErrorMessage });

        var createdDto = await _appointmentService.GetCreatedAppointmentDtoAsync(createResult.Data);
        return ToJson(new
        {
            basarili = true,
            mesaj = "Randevu talebiniz 'Onay Bekliyor' durumunda oluşturuldu.",
            randevu = createdDto
        });
    }

    private static bool TryParseDate(string? raw, out DateOnly date)
    {
        string[] formats = ["yyyy-MM-dd", "dd.MM.yyyy"];
        return DateOnly.TryParseExact(
            raw?.Trim(),
            formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out date);
    }

    private static bool TryParseTime(string? raw, out TimeOnly time)
    {
        string[] formats = ["HH:mm", "H:mm", "HH:mm:ss", "H:mm:ss"];
        return TimeOnly.TryParseExact(
            raw?.Trim(),
            formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out time);
    }

    private static string ToJson(object payload) => JsonSerializer.Serialize(payload, JsonOptions);
}
