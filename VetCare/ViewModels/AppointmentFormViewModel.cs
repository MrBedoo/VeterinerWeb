using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetCare.ViewModels;

public class AppointmentFormViewModel
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Hayvan seçilmelidir.")]
    [Display(Name = "Evcil hayvan")]
    public int PetId { get; set; }
    [Required(ErrorMessage = "Hizmet seçilmelidir.")]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }
    [Required(ErrorMessage = "Veteriner seçilmelidir.")]
    [Display(Name = "Veteriner")]
    public int VeterinarianId { get; set; }
    [Required(ErrorMessage = "Tarih ve saat seçilmelidir.")]
    [Display(Name = "Randevu tarihi ve saati")]
    public DateTime? StartDateTime { get; set; }
    [Display(Name = "Notlar")]
    public string? OwnerNotes { get; set; } = string.Empty;
    public string? DurationText { get; set; }
    public decimal? Price { get; set; }
    public IEnumerable<SelectListItem> Pets { get; set; } = [];
    public IEnumerable<SelectListItem> Services { get; set; } = [];
    public IEnumerable<SelectListItem> Veterinarians { get; set; } = [];
    public IEnumerable<SelectListItem> AvailableTimes { get; set; } = [];
}
