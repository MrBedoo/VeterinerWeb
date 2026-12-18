using System.ComponentModel.DataAnnotations;

namespace VetCare.ViewModels;

public class PetFormViewModel
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Hayvan adı zorunlu.")]
    [Display(Name = "Hayvan adı")]
    public string Name { get; set; } = string.Empty;
    [Required(ErrorMessage = "Tür zorunlu.")]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;
    [Required(ErrorMessage = "Irk zorunlu.")]
    [Display(Name = "Irk")]
    public string Breed { get; set; } = string.Empty;
    [Display(Name = "Doğum tarihi")]
    public DateTime? BirthDate { get; set; }
    [Range(typeof(decimal), "0.001", "1000", ErrorMessage = "Hayvan kilosu 0 ile 1000 kg arasında olmalıdır.")]
    [Display(Name = "Kilosu")]
    public decimal? WeightKg { get; set; }
}
