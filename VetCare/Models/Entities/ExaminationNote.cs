namespace VetCare.Models.Entities;

public class ExaminationNote
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public string Symptoms { get; set; } = string.Empty;
    public string Diagnosis { get; set; } = string.Empty;
    public string Treatment { get; set; } = string.Empty;
    public string Recommendations { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Appointment Appointment { get; set; } = null!;
}
