namespace VetCare.Models.Entities;

public class VeterinarianSpecialty
{
    public int VeterinarianId { get; set; }
    public int SpecialtyId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public Specialty Specialty { get; set; } = null!;
}
