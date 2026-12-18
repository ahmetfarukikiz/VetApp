using System.ComponentModel.DataAnnotations;
using VetApp.Enums;
using VetApp.Helpers;

namespace VetApp.Models.ViewModels.Appointments;

public record MemberAppointmentListItemViewModel(
    int Id,
    int PetId,
    string PetName,
    string PetSpecies,
    int VeterinarianProfileId,
    string VeterinarianName,
    string ServiceName,
    DateOnly AppointmentDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int DurationMinutes,
    decimal Price,
    AppointmentStatus Status,
    string? OwnerNotes,
    string? ExaminationNotes,
    string? StatusReason,
    DateTime CreatedAtUtc);

public record MemberAppointmentsPageViewModel(
    List<MemberAppointmentListItemViewModel> ActiveAppointments,
    List<MemberAppointmentListItemViewModel> PastAppointments);

public record MemberAppointmentDetailsViewModel(
    int Id,
    int PetId,
    string PetName,
    string PetSpecies,
    string PetBreed,
    int VeterinarianProfileId,
    string VeterinarianName,
    string ServiceName,
    DateOnly AppointmentDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int DurationMinutes,
    decimal Price,
    AppointmentStatus Status,
    string? OwnerNotes,
    string? ExaminationNotes,
    string? StatusReason,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public record BookingPetOption(int Id, string Name, int SpeciesId, string SpeciesName, string Breed);

public record BookingServiceOption(
    int Id,
    string Name,
    int DurationMinutes,
    decimal Price,
    List<int> TargetSpeciesIds,
    List<string> TargetSpeciesNames);

public record BookingVetDaySummary(DayOfWeek DayOfWeek, string ShortDayName, TimeOnly StartTime, TimeOnly EndTime);

public record BookingVetOption(
    int ProfileId,
    string FullName,
    List<int> ServiceIds,
    List<BookingVetDaySummary> WorkingDays);

public record AvailableTimeSlot(TimeOnly StartTime, TimeOnly EndTime);

public record VetAvailableSlotsResult(
    int VeterinarianProfileId,
    string VeterinarianName,
    List<AvailableTimeSlot> Slots);

public class CreateAppointmentViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int? ServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int? VeterinarianProfileId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Randevu Tarihi")]
    public DateOnly AppointmentDate { get; set; } = ClinicTimeHelper.Today.AddDays(1);

    [Required(ErrorMessage = "Randevu saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; } = new(10, 0);

    [StringLength(500, ErrorMessage = "Not alanı en fazla 500 karakter olabilir.")]
    [Display(Name = "Hekime Not (İsteğe Bağlı)")]
    public string? OwnerNotes { get; set; }

    public List<BookingPetOption> Pets { get; set; } = [];
    public List<BookingServiceOption> Services { get; set; } = [];
    public List<BookingVetOption> Veterinarians { get; set; } = [];
    public List<DayOfWeek> ClinicOpenDays { get; set; } = [];
}
