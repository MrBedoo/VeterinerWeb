namespace VetCare.Models.Entities;

public class Veterinarian
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int ClinicId { get; set; }
    public string Biography { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public ApplicationUser User { get; set; } = null!;
    public Clinic Clinic { get; set; } = null!;
    public ICollection<VeterinarianSpecialty> VeterinarianSpecialties { get; set; } = new List<VeterinarianSpecialty>();
    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
    public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
