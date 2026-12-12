namespace VetCare.Models.Entities;

public class ClinicWorkingHour
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsClosed { get; set; }
    public Clinic Clinic { get; set; } = null!;
}
