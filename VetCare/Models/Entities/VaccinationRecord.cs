namespace VetCare.Models.Entities;

public class VaccinationRecord
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public int VeterinarianId { get; set; }
    public string VaccineName { get; set; } = string.Empty;
    public DateOnly VaccinationDate { get; set; }
    public DateOnly? NextDoseDate { get; set; }
    public string Notes { get; set; } = string.Empty;
    public Pet Pet { get; set; } = null!;
    public Veterinarian Veterinarian { get; set; } = null!;
}
