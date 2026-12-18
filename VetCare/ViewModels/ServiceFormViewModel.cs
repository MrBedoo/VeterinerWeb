using System.ComponentModel.DataAnnotations;

namespace VetCare.ViewModels;

public class ServiceFormViewModel
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Hizmet adı zorunlu.")]
    [Display(Name = "Hizmet adı")]
    public string Name { get; set; } = string.Empty;
    [Display(Name = "Açıklama")]
    public string Description { get; set; } = string.Empty;
    [Range(1, 1440, ErrorMessage = "Hizmet süresi 1-1440 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int DurationMinutes { get; set; } = 30;
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Hizmet ücreti negatif olamaz.")]
    [Display(Name = "Ücret")]
    public decimal Price { get; set; }
    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;
}
