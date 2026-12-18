using Microsoft.EntityFrameworkCore;
using VetApp.Data;
using VetApp.Entities;
using VetApp.Enums;
using VetApp.Helpers;
using VetApp.Models.Dtos;
using VetApp.Models.ViewModels.Admin;
using VetApp.Models.ViewModels.Appointments;
using VetApp.Models.ViewModels.Vet;

namespace VetApp.Services;

public class AppointmentService
{
    private const int SlotStepMinutes = 15;
    private const int MaxBookingDaysAhead = 180;

    private readonly ApplicationDbContext _db;

    public AppointmentService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<CreateAppointmentViewModel> BuildCreateFormAsync(
        string ownerId,
        int? preselectedVetId = null,
        int? preselectedServiceId = null,
        int? preselectedPetId = null)
    {
        var model = new CreateAppointmentViewModel
        {
            VeterinarianProfileId = preselectedVetId,
            ServiceId = preselectedServiceId,
            PetId = preselectedPetId
        };

        await PopulateBookingOptionsAsync(ownerId, model);

        if (model.PetId is null && model.Pets.Count == 1)
        {
            model.PetId = model.Pets[0].Id;
        }

        // Ön seçili değerler artık aktif/erişilebilir değilse temizle.
        if (model.PetId.HasValue && model.Pets.All(p => p.Id != model.PetId.Value))
            model.PetId = null;

        if (model.ServiceId.HasValue && model.Services.All(s => s.Id != model.ServiceId.Value))
            model.ServiceId = null;

        if (model.VeterinarianProfileId.HasValue && model.Veterinarians.All(v => v.ProfileId != model.VeterinarianProfileId.Value))
            model.VeterinarianProfileId = null;

        return model;
    }

    public async Task PopulateBookingOptionsAsync(string ownerId, CreateAppointmentViewModel model)
    {
        model.Pets = await _db.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == ownerId && p.IsActive)
            .OrderBy(p => p.Name)
            .ThenBy(p => p.Id)
            .Select(p => new BookingPetOption(p.Id, p.Name, p.SpeciesId, p.Species.Name, p.Breed))
            .ToListAsync();

        model.Services = await _db.ClinicServices
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .ThenBy(s => s.Id)
            .Select(s => new BookingServiceOption(
                s.Id,
                s.Name,
                s.DurationMinutes,
                s.Price,
                s.TargetSpecies.Select(sp => sp.Id).ToList(),
                s.TargetSpecies.OrderBy(sp => sp.Name).Select(sp => sp.Name).ToList()))
            .ToListAsync();

        var vetRows = await _db.VeterinarianProfiles
            .AsNoTracking()
            .Where(v => v.User.IsActive)
            .OrderBy(v => v.User.FullName)
            .ThenBy(v => v.Id)
            .Select(v => new
            {
                v.Id,
                v.User.FullName,
                ServiceIds = v.Services
                    .Where(s => s.IsActive)
                    .Select(s => s.Id)
                    .ToList(),
                Availabilities = v.Availabilities
                    .Where(a => a.IsAvailable)
                    .Select(a => new { a.DayOfWeek, a.StartTime, a.EndTime })
                    .ToList()
            })
            .ToListAsync();

        model.Veterinarians = vetRows
            .Select(v => new BookingVetOption(
                v.Id,
                v.FullName,
                v.ServiceIds,
                v.Availabilities
                    .OrderBy(a => TurkishDayHelper.GetMondayFirstOrder(a.DayOfWeek))
                    .Select(a => new BookingVetDaySummary(
                        a.DayOfWeek,
                        TurkishDayHelper.GetShortDayName(a.DayOfWeek),
                        a.StartTime,
                        a.EndTime))
                    .ToList()))
            .ToList();
        model.ClinicOpenDays = await _db.ClinicWorkingHours
            .AsNoTracking()
            .Where(h => h.IsOpen)
            .Select(h => h.DayOfWeek)
            .ToListAsync();
    }

    public async Task<int> ExpirePastPendingAppointmentsAsync()
    {
        var today = ClinicTimeHelper.Today;
        var currentTime = ClinicTimeHelper.CurrentTime;
        var nowUtc = DateTime.UtcNow;

        return await _db.Appointments
            .Where(a =>
                a.Status == AppointmentStatus.Pending &&
                (a.AppointmentDate < today || (a.AppointmentDate == today && a.StartTime <= currentTime)))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.Status, AppointmentStatus.Cancelled)
                .SetProperty(a => a.StatusReason, "Randevu saati onaylanmadan geçtiği için sistem tarafından otomatik iptal edildi.")
                .SetProperty(a => a.UpdatedAtUtc, nowUtc));
    }

    public async Task<ServiceResult<List<VetAvailableSlotsResult>>> GetAvailableSlotsAsync(
        int serviceId,
        DateOnly date,
        int? vetProfileId = null)
    {
        await ExpirePastPendingAppointmentsAsync();

        var today = ClinicTimeHelper.Today;
        if (date < today)
            return ServiceResult<List<VetAvailableSlotsResult>>.Fail("Geçmiş bir tarih için uygun saat sorgulanamaz.");

        if (date > today.AddDays(MaxBookingDaysAhead))
            return ServiceResult<List<VetAvailableSlotsResult>>.Fail($"En fazla {MaxBookingDaysAhead} gün sonrası için randevu sorgulanabilir.");

        var service = await _db.ClinicServices
            .AsNoTracking()
            .Where(s => s.Id == serviceId && s.IsActive)
            .OrderBy(s => s.Id)
            .FirstOrDefaultAsync();

        if (service is null)
            return ServiceResult<List<VetAvailableSlotsResult>>.Fail("Seçilen hizmet bulunamadı veya aktif değil.");

        var clinicHour = await _db.ClinicWorkingHours
            .AsNoTracking()
            .Where(h => h.DayOfWeek == date.DayOfWeek)
            .OrderBy(h => h.Id)
            .FirstOrDefaultAsync();

        if (clinicHour is null || !clinicHour.IsOpen)
            return ServiceResult<List<VetAvailableSlotsResult>>.Ok([]);

        var vetQuery = _db.VeterinarianProfiles
            .AsNoTracking()
            .Where(v => v.User.IsActive && v.Services.Any(s => s.Id == serviceId));

        if (vetProfileId.HasValue)
        {
            vetQuery = vetQuery.Where(v => v.Id == vetProfileId.Value);
        }

        var vets = await vetQuery
            .OrderBy(v => v.User.FullName)
            .ThenBy(v => v.Id)
            .Select(v => new
            {
                v.Id,
                v.User.FullName,
                Availability = v.Availabilities
                    .Where(a => a.DayOfWeek == date.DayOfWeek && a.IsAvailable)
                    .OrderBy(a => a.Id)
                    .Select(a => new { a.StartTime, a.EndTime })
                    .FirstOrDefault()
            })
            .ToListAsync();

        var vetIds = vets.Where(v => v.Availability is not null).Select(v => v.Id).ToList();
        if (vetIds.Count == 0)
            return ServiceResult<List<VetAvailableSlotsResult>>.Ok([]);

        var existingAppointments = await _db.Appointments
            .AsNoTracking()
            .Where(a =>
                vetIds.Contains(a.VeterinarianProfileId) &&
                a.AppointmentDate == date &&
                (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
            .Select(a => new { a.VeterinarianProfileId, a.StartTime, a.EndTime })
            .ToListAsync();

        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var nowTime = ClinicTimeHelper.CurrentTime;
        var results = new List<VetAvailableSlotsResult>();

        foreach (var vet in vets)
        {
            if (vet.Availability is null)
                continue;

            var effectiveStart = clinicHour.OpenTime > vet.Availability.StartTime
                ? clinicHour.OpenTime
                : vet.Availability.StartTime;

            var effectiveEnd = clinicHour.CloseTime < vet.Availability.EndTime
                ? clinicHour.CloseTime
                : vet.Availability.EndTime;

            if (effectiveStart >= effectiveEnd)
                continue;

            var vetBookedSlots = existingAppointments
                .Where(a => a.VeterinarianProfileId == vet.Id)
                .ToList();

            var freeSlots = new List<AvailableTimeSlot>();
            var cursor = effectiveStart.ToTimeSpan();
            var limit = effectiveEnd.ToTimeSpan();

            while (cursor + duration <= limit)
            {
                var candidateStart = TimeOnly.FromTimeSpan(cursor);
                var candidateEnd = TimeOnly.FromTimeSpan(cursor + duration);

                var isPastToday = date == today && candidateStart <= nowTime;
                var hasOverlap = vetBookedSlots.Any(b =>
                    candidateStart < b.EndTime && candidateEnd > b.StartTime);

                if (!isPastToday && !hasOverlap)
                {
                    freeSlots.Add(new AvailableTimeSlot(candidateStart, candidateEnd));
                }

                cursor += TimeSpan.FromMinutes(SlotStepMinutes);
            }

            if (freeSlots.Count > 0)
            {
                results.Add(new VetAvailableSlotsResult(vet.Id, vet.FullName, freeSlots));
            }
        }

        return ServiceResult<List<VetAvailableSlotsResult>>.Ok(results);
    }

    public async Task<ServiceResult<AvailableSlotsResponseDto>> GetAvailableSlotsReportAsync(
        int serviceId,
        DateOnly date,
        int? vetProfileId = null)
    {
        var today = ClinicTimeHelper.Today;
        if (date < today)
            return ServiceResult<AvailableSlotsResponseDto>.Fail("Geçmiş bir tarih için uygun saat sorgulanamaz.");

        if (date > today.AddDays(MaxBookingDaysAhead))
            return ServiceResult<AvailableSlotsResponseDto>.Fail($"En fazla {MaxBookingDaysAhead} gün sonrası için randevu sorgulanabilir.");

        var service = await _db.ClinicServices
            .AsNoTracking()
            .Where(s => s.Id == serviceId && s.IsActive)
            .OrderBy(s => s.Id)
            .Select(s => new { s.Id, s.Name, s.DurationMinutes, s.Price })
            .FirstOrDefaultAsync();

        if (service is null)
            return ServiceResult<AvailableSlotsResponseDto>.Fail("Seçilen hizmet bulunamadı veya aktif değil.");

        var dayName = TurkishDayHelper.GetDayName(date.DayOfWeek);
        var clinicHour = await _db.ClinicWorkingHours
            .AsNoTracking()
            .Where(h => h.DayOfWeek == date.DayOfWeek)
            .OrderBy(h => h.Id)
            .FirstOrDefaultAsync();

        if (clinicHour is null || !clinicHour.IsOpen)
        {
            return ServiceResult<AvailableSlotsResponseDto>.Ok(new AvailableSlotsResponseDto(
                service.Id,
                service.Name,
                service.DurationMinutes,
                service.Price,
                date,
                dayName,
                ClinicIsOpen: false,
                Message: $"Kliniğimiz {dayName} günleri kapalıdır.",
                Veterinarians: []));
        }

        var slotsResult = await GetAvailableSlotsAsync(serviceId, date, vetProfileId);
        if (!slotsResult.Succeeded)
            return ServiceResult<AvailableSlotsResponseDto>.Fail(slotsResult.ErrorMessage!);

        var vetDtos = slotsResult.Data!
            .Select(v => new VetAvailableSlotsDto(
                v.VeterinarianProfileId,
                v.VeterinarianName,
                v.Slots.Select(s => new TimeSlotDto(s.StartTime.ToString("HH:mm"), s.EndTime.ToString("HH:mm"))).ToList()))
            .ToList();

        string? message = null;
        if (vetDtos.Count == 0)
        {
            if (vetProfileId.HasValue)
            {
                var vetInfo = await _db.VeterinarianProfiles
                    .AsNoTracking()
                    .Where(v => v.Id == vetProfileId.Value && v.User.IsActive)
                    .OrderBy(v => v.Id)
                    .Select(v => new
                    {
                        v.User.FullName,
                        OffersService = v.Services.Any(s => s.Id == serviceId),
                        WorksOnDay = v.Availabilities.Any(a => a.DayOfWeek == date.DayOfWeek && a.IsAvailable)
                    })
                    .FirstOrDefaultAsync();

                if (vetInfo is null)
                    message = "Seçilen veteriner hekim aktif değil.";
                else if (!vetInfo.OffersService)
                    message = $"{vetInfo.FullName} bu hizmeti vermemektedir.";
                else if (!vetInfo.WorksOnDay)
                    message = $"{vetInfo.FullName} {dayName} günleri çalışmamaktadır.";
                else
                    message = $"{vetInfo.FullName} için {date:dd.MM.yyyy} tarihinde uygun boş saat kalmamıştır.";
            }
            else
            {
                message = $"{date:dd.MM.yyyy} ({dayName}) tarihinde bu hizmet için uygun boş saat bulunmamaktadır.";
            }
        }

        return ServiceResult<AvailableSlotsResponseDto>.Ok(new AvailableSlotsResponseDto(
            service.Id,
            service.Name,
            service.DurationMinutes,
            service.Price,
            date,
            dayName,
            ClinicIsOpen: true,
            Message: message,
            Veterinarians: vetDtos));
    }

    public async Task<CreatedAppointmentDto?> GetCreatedAppointmentDtoAsync(int appointmentId)
    {
        var row = await _db.Appointments
            .AsNoTracking()
            .Where(a => a.Id == appointmentId)
            .OrderBy(a => a.Id)
            .Select(a => new
            {
                a.Id,
                a.PetId,
                a.ServiceId,
                a.VeterinarianProfileId,
                a.AppointmentDate,
                a.StartTime,
                a.EndTime,
                a.DurationMinutesAtBooking,
                a.PriceAtBooking,
                a.Status
            })
            .FirstOrDefaultAsync();

        if (row is null)
            return null;

        return new CreatedAppointmentDto(
            row.Id,
            row.PetId,
            row.ServiceId,
            row.VeterinarianProfileId,
            row.AppointmentDate,
            row.StartTime.ToString("HH:mm"),
            row.EndTime.ToString("HH:mm"),
            row.DurationMinutesAtBooking,
            row.PriceAtBooking,
            row.Status.ToString());
    }

    public async Task<ServiceResult<int>> CreateAppointmentAsync(
        string ownerId,
        int petId,
        int serviceId,
        int vetProfileId,
        DateOnly appointmentDate,
        TimeOnly startTime,
        string? ownerNotes)
    {
        await ExpirePastPendingAppointmentsAsync();

        var today = ClinicTimeHelper.Today;
        var nowTime = ClinicTimeHelper.CurrentTime;

        if (appointmentDate < today)
            return ServiceResult<int>.Fail("Geçmiş bir tarihe randevu oluşturulamaz.");

        if (appointmentDate > today.AddDays(MaxBookingDaysAhead))
            return ServiceResult<int>.Fail($"En fazla {MaxBookingDaysAhead} gün sonrası için randevu alabilirsiniz.");

        if (appointmentDate == today && startTime <= nowTime)
            return ServiceResult<int>.Fail("Bugün için seçtiğiniz saat geçmiş; lütfen ilerleyen bir saat seçiniz.");

        var trimmedNotes = string.IsNullOrWhiteSpace(ownerNotes) ? null : ownerNotes.Trim();
        if (trimmedNotes is { Length: > 500 })
            return ServiceResult<int>.Fail("Hekime not en fazla 500 karakter olabilir.");

        var pet = await _db.Pets
            .AsNoTracking()
            .Where(p => p.Id == petId && p.OwnerId == ownerId && p.IsActive)
            .OrderBy(p => p.Id)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.SpeciesId,
                SpeciesName = p.Species.Name
            })
            .FirstOrDefaultAsync();

        if (pet is null)
            return ServiceResult<int>.Fail("Seçilen evcil hayvan bulunamadı veya hesabınıza ait değil.");

        var service = await _db.ClinicServices
            .AsNoTracking()
            .Where(s => s.Id == serviceId && s.IsActive)
            .OrderBy(s => s.Id)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.DurationMinutes,
                s.Price,
                TargetSpeciesIds = s.TargetSpecies.Select(sp => sp.Id).ToList(),
                TargetSpeciesNames = s.TargetSpecies.OrderBy(sp => sp.Name).Select(sp => sp.Name).ToList()
            })
            .FirstOrDefaultAsync();

        if (service is null)
            return ServiceResult<int>.Fail("Seçilen hizmet bulunamadı veya şu anda aktif değil.");

        if (service.TargetSpeciesIds.Count > 0 && !service.TargetSpeciesIds.Contains(pet.SpeciesId))
        {
            var allowedText = string.Join(", ", service.TargetSpeciesNames);
            return ServiceResult<int>.Fail(
                $"'{pet.Name}' ({pet.SpeciesName}) için '{service.Name}' hizmeti uygun değildir. Bu hizmet yalnızca şu türler için geçerlidir: {allowedText}.");
        }

        var endTimeSpan = startTime.ToTimeSpan() + TimeSpan.FromMinutes(service.DurationMinutes);
        if (endTimeSpan >= TimeSpan.FromHours(24))
            return ServiceResult<int>.Fail("Seçilen başlangıç saati ve hizmet süresi gün sonunu aşıyor.");

        var endTime = TimeOnly.FromTimeSpan(endTimeSpan);

        var vet = await _db.VeterinarianProfiles
            .AsNoTracking()
            .Where(v => v.Id == vetProfileId && v.User.IsActive)
            .OrderBy(v => v.Id)
            .Select(v => new
            {
                v.Id,
                v.User.FullName,
                OffersService = v.Services.Any(s => s.Id == serviceId),
                Availability = v.Availabilities
                    .Where(a => a.DayOfWeek == appointmentDate.DayOfWeek)
                    .OrderBy(a => a.Id)
                    .Select(a => new { a.IsAvailable, a.StartTime, a.EndTime })
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync();

        if (vet is null)
            return ServiceResult<int>.Fail("Seçilen veteriner hekim bulunamadı veya şu anda aktif değil.");

        if (!vet.OffersService)
            return ServiceResult<int>.Fail($"{vet.FullName}, '{service.Name}' hizmetini vermemektedir. Lütfen bu hizmeti sunan bir hekim seçiniz.");

        var dayName = TurkishDayHelper.GetDayName(appointmentDate.DayOfWeek);

        var clinicHour = await _db.ClinicWorkingHours
            .AsNoTracking()
            .Where(h => h.DayOfWeek == appointmentDate.DayOfWeek)
            .OrderBy(h => h.Id)
            .FirstOrDefaultAsync();

        if (clinicHour is null || !clinicHour.IsOpen)
            return ServiceResult<int>.Fail($"Kliniğimiz {dayName} günleri kapalıdır.");

        if (startTime < clinicHour.OpenTime || endTime > clinicHour.CloseTime)
            return ServiceResult<int>.Fail(
                $"Seçtiğiniz {startTime:HH\\:mm}–{endTime:HH\\:mm} aralığı ({service.DurationMinutes} dk) kliniğin {dayName} çalışma saatleri ({clinicHour.OpenTime:HH\\:mm}–{clinicHour.CloseTime:HH\\:mm}) dışındadır.");

        if (vet.Availability is null || !vet.Availability.IsAvailable)
            return ServiceResult<int>.Fail($"{vet.FullName} {dayName} günleri müsait değildir.");

        if (startTime < vet.Availability.StartTime || endTime > vet.Availability.EndTime)
            return ServiceResult<int>.Fail(
                $"Seçtiğiniz {startTime:HH\\:mm}–{endTime:HH\\:mm} aralığı ({service.DurationMinutes} dk), {vet.FullName} hekiminin {dayName} müsaitlik saatleri ({vet.Availability.StartTime:HH\\:mm}–{vet.Availability.EndTime:HH\\:mm}) dışındadır.");

        var vetConflict = await _db.Appointments
            .AsNoTracking()
            .Where(a =>
                a.VeterinarianProfileId == vetProfileId &&
                a.AppointmentDate == appointmentDate &&
                (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved) &&
                a.StartTime < endTime &&
                a.EndTime > startTime)
            .OrderBy(a => a.StartTime)
            .Select(a => new { a.StartTime, a.EndTime })
            .FirstOrDefaultAsync();

        if (vetConflict is not null)
            return ServiceResult<int>.Fail(
                $"{vet.FullName}, {appointmentDate:dd.MM.yyyy} tarihinde {vetConflict.StartTime:HH\\:mm}–{vetConflict.EndTime:HH\\:mm} arasında başka bir randevu nedeniyle müsait değil. Lütfen farklı bir saat seçiniz.");

        var petConflict = await _db.Appointments
            .AsNoTracking()
            .Where(a =>
                a.PetId == petId &&
                a.AppointmentDate == appointmentDate &&
                (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved) &&
                a.StartTime < endTime &&
                a.EndTime > startTime)
            .OrderBy(a => a.StartTime)
            .Select(a => new { a.StartTime, a.EndTime })
            .FirstOrDefaultAsync();

        if (petConflict is not null)
            return ServiceResult<int>.Fail(
                $"'{pet.Name}' için {appointmentDate:dd.MM.yyyy} tarihinde {petConflict.StartTime:HH\\:mm}–{petConflict.EndTime:HH\\:mm} aralığında zaten aktif bir randevu bulunmaktadır.");

        var appointment = new Appointment
        {
            PetId = pet.Id,
            OwnerId = ownerId,
            VeterinarianProfileId = vet.Id,
            ServiceId = service.Id,
            AppointmentDate = appointmentDate,
            StartTime = startTime,
            EndTime = endTime,
            DurationMinutesAtBooking = service.DurationMinutes,
            PriceAtBooking = service.Price,
            Status = AppointmentStatus.Pending,
            OwnerNotes = trimmedNotes,
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync();

        return ServiceResult<int>.Ok(appointment.Id);
    }

    public async Task<MemberAppointmentsPageViewModel> GetMemberAppointmentsAsync(string ownerId)
    {
        await ExpirePastPendingAppointmentsAsync();

        var today = ClinicTimeHelper.Today;
        var currentTime = ClinicTimeHelper.CurrentTime;

        var all = await _db.Appointments
            .AsNoTracking()
            .Where(a => a.OwnerId == ownerId)
            .Select(a => new MemberAppointmentListItemViewModel(
                a.Id,
                a.PetId,
                a.Pet.Name,
                a.Pet.Species.Name,
                a.VeterinarianProfileId,
                a.VeterinarianProfile.User.FullName,
                a.Service.Name,
                a.AppointmentDate,
                a.StartTime,
                a.EndTime,
                a.DurationMinutesAtBooking,
                a.PriceAtBooking,
                a.Status,
                a.OwnerNotes,
                a.ExaminationNotes,
                a.StatusReason,
                a.CreatedAtUtc))
            .ToListAsync();

        var active = all
            .Where(a => AppointmentStatusHelper.IsUpcomingOrInProgress(a.Status, a.AppointmentDate, a.EndTime, today, currentTime))
            .OrderBy(a => a.AppointmentDate)
            .ThenBy(a => a.StartTime)
            .ToList();

        var past = all
            .Where(a => !AppointmentStatusHelper.IsUpcomingOrInProgress(a.Status, a.AppointmentDate, a.EndTime, today, currentTime))
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.StartTime)
            .ToList();

        return new MemberAppointmentsPageViewModel(active, past);
    }

    public async Task<MemberAppointmentDetailsViewModel?> GetMemberAppointmentDetailsAsync(int appointmentId, string ownerId)
    {
        await ExpirePastPendingAppointmentsAsync();

        return await _db.Appointments
            .AsNoTracking()
            .Where(a => a.Id == appointmentId && a.OwnerId == ownerId)
            .OrderBy(a => a.Id)
            .Select(a => new MemberAppointmentDetailsViewModel(
                a.Id,
                a.PetId,
                a.Pet.Name,
                a.Pet.Species.Name,
                a.Pet.Breed,
                a.VeterinarianProfileId,
                a.VeterinarianProfile.User.FullName,
                a.Service.Name,
                a.AppointmentDate,
                a.StartTime,
                a.EndTime,
                a.DurationMinutesAtBooking,
                a.PriceAtBooking,
                a.Status,
                a.OwnerNotes,
                a.ExaminationNotes,
                a.StatusReason,
                a.CreatedAtUtc,
                a.UpdatedAtUtc))
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult> CancelByMemberAsync(int appointmentId, string ownerId, string? reason = null)
    {
        await ExpirePastPendingAppointmentsAsync();

        var appointment = await _db.Appointments
            .Where(a => a.Id == appointmentId && a.OwnerId == ownerId)
            .OrderBy(a => a.Id)
            .FirstOrDefaultAsync();

        if (appointment is null)
            return ServiceResult.Fail("Randevu bulunamadı.");

        if (!AppointmentStatusHelper.IsActiveStatus(appointment.Status))
            return ServiceResult.Fail("Yalnızca onay bekleyen veya onaylanmış randevular iptal edilebilir.");

        var today = ClinicTimeHelper.Today;
        var currentTime = ClinicTimeHelper.CurrentTime;
        if (!AppointmentStatusHelper.CanMemberCancel(appointment.Status, appointment.AppointmentDate, appointment.StartTime, today, currentTime))
            return ServiceResult.Fail("Başlangıç saati gelmiş veya geçmiş bir randevu iptal edilemez.");

        if (!TryNormalizeStatusReason(reason, "Randevu hayvan sahibi tarafından iptal edildi.", out var normalizedReason, out var reasonError))
            return ServiceResult.Fail(reasonError!);

        appointment.Status = AppointmentStatus.Cancelled;
        appointment.StatusReason = normalizedReason;
        appointment.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<VetAppointmentsPageViewModel> GetVetAppointmentsAsync(string vetUserId)
    {
        await ExpirePastPendingAppointmentsAsync();

        var today = ClinicTimeHelper.Today;
        var currentTime = ClinicTimeHelper.CurrentTime;

        var all = await _db.Appointments
            .AsNoTracking()
            .Where(a => a.VeterinarianProfile.UserId == vetUserId)
            .Select(a => new VetAppointmentListItemViewModel(
                a.Id,
                a.PetId,
                a.Pet.Name,
                a.Pet.Species.Name,
                a.Pet.Breed,
                a.Owner.FullName,
                a.Owner.PhoneNumber,
                a.Service.Name,
                a.AppointmentDate,
                a.StartTime,
                a.EndTime,
                a.DurationMinutesAtBooking,
                a.PriceAtBooking,
                a.Status,
                a.OwnerNotes,
                a.ExaminationNotes,
                a.StatusReason,
                a.CreatedAtUtc))
            .ToListAsync();

        // Öncelik sırası: 0 = Sonuçlandırılmayı bekleyenler, 1 = Onay bekleyenler, 2 = Devam eden / yaklaşan onaylılar
        int GetActivePriority(VetAppointmentListItemViewModel a)
        {
            if (AppointmentStatusHelper.IsAwaitingOutcome(a.Status, a.AppointmentDate, a.EndTime, today, currentTime))
                return 0;

            if (a.Status == AppointmentStatus.Pending)
                return 1;

            return 2;
        }

        var active = all
            .Where(a => AppointmentStatusHelper.IsActiveStatus(a.Status))
            .OrderBy(GetActivePriority)
            .ThenBy(a => a.AppointmentDate)
            .ThenBy(a => a.StartTime)
            .ToList();

        var past = all
            .Where(a => !AppointmentStatusHelper.IsActiveStatus(a.Status))
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.StartTime)
            .ToList();

        return new VetAppointmentsPageViewModel(active, past);
    }

    public async Task<VetAppointmentDetailsViewModel?> GetVetAppointmentDetailsAsync(int appointmentId, string vetUserId)
    {
        await ExpirePastPendingAppointmentsAsync();

        return await _db.Appointments
            .AsNoTracking()
            .Where(a => a.Id == appointmentId && a.VeterinarianProfile.UserId == vetUserId)
            .OrderBy(a => a.Id)
            .Select(a => new VetAppointmentDetailsViewModel(
                a.Id,
                a.PetId,
                a.Pet.Name,
                a.Pet.Species.Name,
                a.Pet.Breed,
                a.Pet.BirthDate,
                a.Pet.WeightKg,
                a.Pet.PhotoPath,
                a.Owner.FullName,
                a.Owner.PhoneNumber,
                a.Service.Name,
                a.AppointmentDate,
                a.StartTime,
                a.EndTime,
                a.DurationMinutesAtBooking,
                a.PriceAtBooking,
                a.Status,
                a.OwnerNotes,
                a.ExaminationNotes,
                a.StatusReason,
                a.CreatedAtUtc,
                a.UpdatedAtUtc,
                a.Pet.VaccinationRecords
                    .OrderByDescending(v => v.AdministeredDate)
                    .ThenByDescending(v => v.Id)
                    .Select(v => new VetAppointmentVaccinationSummary(
                        v.VaccineName,
                        v.AdministeredDate,
                        v.NextDueDate))
                    .ToList()))
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult> ApproveByVetAsync(int appointmentId, string vetUserId)
    {
        await ExpirePastPendingAppointmentsAsync();

        var appointment = await _db.Appointments
            .Where(a => a.Id == appointmentId && a.VeterinarianProfile.UserId == vetUserId)
            .OrderBy(a => a.Id)
            .FirstOrDefaultAsync();

        if (appointment is null)
            return ServiceResult.Fail("Randevu bulunamadı veya size atanmamış.");

        if (appointment.Status != AppointmentStatus.Pending)
            return ServiceResult.Fail("Yalnızca onay bekleyen randevular onaylanabilir.");

        var today = ClinicTimeHelper.Today;
        var currentTime = ClinicTimeHelper.CurrentTime;
        if (AppointmentStatusHelper.HasStarted(appointment.AppointmentDate, appointment.StartTime, today, currentTime))
            return ServiceResult.Fail("Başlangıç saati geçmiş bir randevu onaylanamaz.");

        appointment.Status = AppointmentStatus.Approved;
        appointment.StatusReason = null;
        appointment.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RejectByVetAsync(int appointmentId, string vetUserId, string? reason)
    {
        await ExpirePastPendingAppointmentsAsync();

        var appointment = await _db.Appointments
            .Where(a => a.Id == appointmentId && a.VeterinarianProfile.UserId == vetUserId)
            .OrderBy(a => a.Id)
            .FirstOrDefaultAsync();

        if (appointment is null)
            return ServiceResult.Fail("Randevu bulunamadı veya size atanmamış.");

        if (appointment.Status != AppointmentStatus.Pending)
            return ServiceResult.Fail("Yalnızca onay bekleyen randevular reddedilebilir.");

        if (!TryNormalizeStatusReason(reason, "Randevu veteriner hekim tarafından reddedildi.", out var normalizedReason, out var reasonError))
            return ServiceResult.Fail(reasonError!);

        appointment.Status = AppointmentStatus.Rejected;
        appointment.StatusReason = normalizedReason;
        appointment.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CompleteByVetAsync(int appointmentId, string vetUserId, string examinationNotes)
    {
        var appointment = await _db.Appointments
            .Where(a => a.Id == appointmentId && a.VeterinarianProfile.UserId == vetUserId)
            .OrderBy(a => a.Id)
            .FirstOrDefaultAsync();

        if (appointment is null)
            return ServiceResult.Fail("Randevu bulunamadı veya size atanmamış.");

        if (appointment.Status != AppointmentStatus.Approved)
            return ServiceResult.Fail("Yalnızca onaylanmış randevular tamamlanabilir.");

        var today = ClinicTimeHelper.Today;
        var currentTime = ClinicTimeHelper.CurrentTime;
        if (!AppointmentStatusHelper.CanVetComplete(appointment.Status, appointment.AppointmentDate, appointment.StartTime, today, currentTime))
            return ServiceResult.Fail(
                $"Başlangıç saati ({appointment.AppointmentDate:dd.MM.yyyy} {appointment.StartTime:HH\\:mm}) henüz gelmemiş bir randevu tamamlanamaz.");

        var trimmedNotes = examinationNotes?.Trim() ?? string.Empty;
        if (trimmedNotes.Length < 5)
            return ServiceResult.Fail("Muayene notu en az 5 karakter olmalıdır.");

        if (trimmedNotes.Length > 2000)
            return ServiceResult.Fail("Muayene notu en fazla 2000 karakter olabilir.");

        appointment.Status = AppointmentStatus.Completed;
        appointment.ExaminationNotes = trimmedNotes;
        appointment.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> MarkNoShowByVetAsync(int appointmentId, string vetUserId, string? reason)
    {
        var appointment = await _db.Appointments
            .Where(a => a.Id == appointmentId && a.VeterinarianProfile.UserId == vetUserId)
            .OrderBy(a => a.Id)
            .FirstOrDefaultAsync();

        if (appointment is null)
            return ServiceResult.Fail("Randevu bulunamadı veya size atanmamış.");

        if (appointment.Status != AppointmentStatus.Approved)
            return ServiceResult.Fail("Yalnızca onaylanmış randevular 'Gelmedi' olarak işaretlenebilir.");

        var today = ClinicTimeHelper.Today;
        var currentTime = ClinicTimeHelper.CurrentTime;
        if (!AppointmentStatusHelper.CanVetMarkNoShow(appointment.Status, appointment.AppointmentDate, appointment.EndTime, today, currentTime))
            return ServiceResult.Fail(
                $"Randevu bitiş saati ({appointment.AppointmentDate:dd.MM.yyyy} {appointment.EndTime:HH\\:mm}) geçmeden gelmedi olarak işaretlenemez.");

        if (!TryNormalizeStatusReason(reason, "Hasta randevuya katılım sağlamadı.", out var normalizedReason, out var reasonError))
            return ServiceResult.Fail(reasonError!);

        appointment.Status = AppointmentStatus.NoShow;
        appointment.StatusReason = normalizedReason;
        appointment.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<AdminAppointmentsIndexViewModel> GetAdminAppointmentsAsync(
        AppointmentStatus? status = null,
        int? veterinarianProfileId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        string? search = null)
    {
        await ExpirePastPendingAppointmentsAsync();

        var veterinarians = await _db.VeterinarianProfiles
            .AsNoTracking()
            .OrderByDescending(v => v.User.IsActive)
            .ThenBy(v => v.User.FullName)
            .Select(v => new AdminVetFilterOption(v.Id, v.User.FullName, v.User.IsActive))
            .ToListAsync();

        var totalCount = await _db.Appointments.AsNoTracking().CountAsync();
        var pendingCount = await _db.Appointments.AsNoTracking().CountAsync(a => a.Status == AppointmentStatus.Pending);
        var approvedCount = await _db.Appointments.AsNoTracking().CountAsync(a => a.Status == AppointmentStatus.Approved);
        var completedCount = await _db.Appointments.AsNoTracking().CountAsync(a => a.Status == AppointmentStatus.Completed);

        var query = _db.Appointments.AsNoTracking();

        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        if (veterinarianProfileId.HasValue)
            query = query.Where(a => a.VeterinarianProfileId == veterinarianProfileId.Value);

        if (fromDate.HasValue)
            query = query.Where(a => a.AppointmentDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(a => a.AppointmentDate <= toDate.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(a =>
                EF.Functions.ILike(a.Pet.Name, term) ||
                EF.Functions.ILike(a.Owner.FullName, term) ||
                EF.Functions.ILike(a.VeterinarianProfile.User.FullName, term) ||
                EF.Functions.ILike(a.Service.Name, term));
        }

        var appointments = await query
            .OrderByDescending(a => a.AppointmentDate)
            .ThenByDescending(a => a.StartTime)
            .ThenByDescending(a => a.Id)
            .Select(a => new AdminAppointmentListItemViewModel(
                a.Id,
                a.PetId,
                a.Pet.Name,
                a.Pet.Species.Name,
                a.Owner.FullName,
                a.Owner.PhoneNumber,
                a.VeterinarianProfileId,
                a.VeterinarianProfile.User.FullName,
                a.Service.Name,
                a.AppointmentDate,
                a.StartTime,
                a.EndTime,
                a.DurationMinutesAtBooking,
                a.PriceAtBooking,
                a.Status,
                a.OwnerNotes,
                a.ExaminationNotes,
                a.StatusReason))
            .ToListAsync();

        return new AdminAppointmentsIndexViewModel
        {
            Status = status,
            VeterinarianProfileId = veterinarianProfileId,
            FromDate = fromDate,
            ToDate = toDate,
            Search = search?.Trim(),
            TotalCount = totalCount,
            PendingCount = pendingCount,
            ApprovedCount = approvedCount,
            CompletedCount = completedCount,
            Veterinarians = veterinarians,
            Appointments = appointments
        };
    }

    public async Task<AdminAppointmentDetailsViewModel?> GetAdminAppointmentDetailsAsync(int appointmentId)
    {
        await ExpirePastPendingAppointmentsAsync();

        return await _db.Appointments
            .AsNoTracking()
            .Where(a => a.Id == appointmentId)
            .OrderBy(a => a.Id)
            .Select(a => new AdminAppointmentDetailsViewModel(
                a.Id,
                a.PetId,
                a.Pet.Name,
                a.Pet.Species.Name,
                a.Pet.Breed,
                a.Owner.FullName,
                a.Owner.Email,
                a.Owner.PhoneNumber,
                a.VeterinarianProfileId,
                a.VeterinarianProfile.User.FullName,
                a.Service.Name,
                a.AppointmentDate,
                a.StartTime,
                a.EndTime,
                a.DurationMinutesAtBooking,
                a.PriceAtBooking,
                a.Status,
                a.OwnerNotes,
                a.ExaminationNotes,
                a.StatusReason,
                a.CreatedAtUtc,
                a.UpdatedAtUtc))
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult> ApproveByAdminAsync(int appointmentId)
    {
        await ExpirePastPendingAppointmentsAsync();

        var appointment = await _db.Appointments
            .Where(a => a.Id == appointmentId)
            .OrderBy(a => a.Id)
            .FirstOrDefaultAsync();

        if (appointment is null)
            return ServiceResult.Fail("Randevu bulunamadı.");

        if (appointment.Status != AppointmentStatus.Pending)
            return ServiceResult.Fail("Yalnızca onay bekleyen randevular onaylanabilir.");

        var today = ClinicTimeHelper.Today;
        var currentTime = ClinicTimeHelper.CurrentTime;
        if (AppointmentStatusHelper.HasStarted(appointment.AppointmentDate, appointment.StartTime, today, currentTime))
            return ServiceResult.Fail("Başlangıç saati geçmiş bir randevu onaylanamaz.");

        appointment.Status = AppointmentStatus.Approved;
        appointment.StatusReason = null;
        appointment.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RejectByAdminAsync(int appointmentId, string? reason)
    {
        await ExpirePastPendingAppointmentsAsync();

        var appointment = await _db.Appointments
            .Where(a => a.Id == appointmentId)
            .OrderBy(a => a.Id)
            .FirstOrDefaultAsync();

        if (appointment is null)
            return ServiceResult.Fail("Randevu bulunamadı.");

        if (appointment.Status != AppointmentStatus.Pending)
            return ServiceResult.Fail("Yalnızca onay bekleyen randevular reddedilebilir.");

        if (!TryNormalizeStatusReason(reason, "Randevu klinik yönetimi tarafından reddedildi.", out var normalizedReason, out var reasonError))
            return ServiceResult.Fail(reasonError!);

        appointment.Status = AppointmentStatus.Rejected;
        appointment.StatusReason = normalizedReason;
        appointment.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CancelByAdminAsync(int appointmentId, string? reason)
    {
        await ExpirePastPendingAppointmentsAsync();

        var appointment = await _db.Appointments
            .Where(a => a.Id == appointmentId)
            .OrderBy(a => a.Id)
            .FirstOrDefaultAsync();

        if (appointment is null)
            return ServiceResult.Fail("Randevu bulunamadı.");

        if (!AppointmentStatusHelper.IsActiveStatus(appointment.Status))
            return ServiceResult.Fail("Yalnızca onay bekleyen veya onaylanmış randevular iptal edilebilir.");

        var today = ClinicTimeHelper.Today;
        var currentTime = ClinicTimeHelper.CurrentTime;
        if (AppointmentStatusHelper.HasStarted(appointment.AppointmentDate, appointment.StartTime, today, currentTime))
            return ServiceResult.Fail("Başlangıç saati gelmiş veya geçmiş bir randevu iptal edilemez.");

        if (!TryNormalizeStatusReason(reason, "Randevu klinik yönetimi tarafından iptal edildi.", out var normalizedReason, out var reasonError))
            return ServiceResult.Fail(reasonError!);

        appointment.Status = AppointmentStatus.Cancelled;
        appointment.StatusReason = normalizedReason;
        appointment.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private static bool TryNormalizeStatusReason(
        string? rawReason,
        string defaultReason,
        out string normalized,
        out string? errorMessage)
    {
        var trimmed = string.IsNullOrWhiteSpace(rawReason) ? defaultReason : rawReason.Trim();
        if (trimmed.Length > 500)
        {
            normalized = string.Empty;
            errorMessage = "Açıklama metni en fazla 500 karakter olabilir.";
            return false;
        }

        normalized = trimmed;
        errorMessage = null;
        return true;
    }
}
