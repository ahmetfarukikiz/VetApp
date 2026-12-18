using System.ComponentModel;

namespace VetApp.Models.Dtos;

public record TimeSlotDto(string StartTime, string EndTime);

public record VetAvailableSlotsDto(
    int VeterinarianProfileId,
    string VeterinarianName,
    List<TimeSlotDto> Slots);

public record AvailableSlotsResponseDto(
    int ServiceId,
    string ServiceName,
    int DurationMinutes,
    decimal Price,
    DateOnly Date,
    string DayName,
    bool ClinicIsOpen,
    string? Message,
    List<VetAvailableSlotsDto> Veterinarians);

public record CreateAppointmentApiRequest(
    int PetId,
    int ServiceId,
    int VeterinarianProfileId,
    DateOnly AppointmentDate,
    [property: DefaultValue("11:00")]
    [property: Description("Randevu başlangıç saati (HH:mm veya HH:mm:ss, örn. 11:00)")]
    string StartTime,
    string? OwnerNotes = null);

public record CreatedAppointmentDto(
    int Id,
    int PetId,
    int ServiceId,
    int VeterinarianProfileId,
    DateOnly AppointmentDate,
    string StartTime,
    string EndTime,
    int DurationMinutesAtBooking,
    decimal PriceAtBooking,
    string Status);
