using System.ComponentModel.DataAnnotations;

namespace VetCare.DTOs;

public sealed record VeterinarianDto(int Id, string Name, IReadOnlyList<string> Specialties);
public sealed record ServiceDto(int Id, string Name, int DurationMinutes, decimal Price);
public sealed record AvailableVeterinarianDto(int Id, string Name, IReadOnlyList<string> AvailableSlots);
public sealed record AvailabilityDto(int ServiceId, string Date, int DurationMinutes, IReadOnlyList<AvailableVeterinarianDto> Veterinarians);
public sealed record VaccinationDto(string VaccineName, string VaccinationDate, string? NextDoseDate, string? VeterinarianName, string Notes);
public sealed record PetVaccinationDto(int PetId, string PetName, IReadOnlyList<VaccinationDto> Vaccinations);
public sealed record AppointmentRequestDto
{
    [Required] public int PetId { get; init; }
    [Required] public int ServiceId { get; init; }
    [Required] public int VeterinarianId { get; init; }
    [Required] public DateOnly Date { get; init; }
    [Required] public TimeOnly StartTime { get; init; }
    public string Notes { get; init; } = string.Empty;
}
public sealed record AppointmentDto(
    int Id, int PetId, string PetName, int ServiceId, string ServiceName,
    int VeterinarianId, string VeterinarianName, DateTime StartDateTime,
    DateTime EndDateTime, decimal Price, string Status, string Notes);
public sealed record ServiceReportDto(
    int ServiceId, string ServiceName, int TotalAppointments,
    int CompletedAppointments, int CancelledAppointments, decimal CompletedRevenue);
