namespace VetApp.Models.Dtos;

public enum PetVaccinationAccessOutcome
{
    Found,
    NotFound,
    Forbidden
}

public record VaccinationRecordDto(
    int Id,
    string VaccineName,
    DateOnly AdministeredDate,
    DateOnly? NextDueDate,
    string Status,
    string? Notes,
    string? RecordedBy);

public record PetVaccinationReportDto(
    int PetId,
    string PetName,
    string Species,
    string Breed,
    int TotalCount,
    List<VaccinationRecordDto> OverdueVaccinations,
    List<VaccinationRecordDto> UpcomingVaccinations,
    List<VaccinationRecordDto> AllVaccinations);
