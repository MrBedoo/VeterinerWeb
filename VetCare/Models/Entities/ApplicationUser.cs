using Microsoft.AspNetCore.Identity;

namespace VetCare.Models.Entities;

public class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    public Veterinarian? Veterinarian { get; set; }
}
