using System.ComponentModel.DataAnnotations;

namespace VetCare.ViewModels;

public class VaccinationEditViewModel
{
    [Required(ErrorMessage = "Aşı adı zorunlu.")]
    [Display(Name = "Aşı adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uygulama tarihini girin.")]
    [Display(Name = "Uygulama tarihi")]
    public DateOnly? VaccinationDate { get; set; }

    [Display(Name = "Sonraki doz tarihi")]
    public DateOnly? NextDoseDate { get; set; }

    [Display(Name = "Notlar")]
    public string? Notes { get; set; }
}
