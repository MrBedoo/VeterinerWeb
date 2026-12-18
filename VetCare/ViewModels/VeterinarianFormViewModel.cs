using System.ComponentModel.DataAnnotations;

namespace VetCare.ViewModels;

public class VeterinarianFormViewModel
{
    public int Id {get;set;}
    [Required][EmailAddress] public string Email {get;set;}=string.Empty;
    [Required] public string FirstName {get;set;}=string.Empty;
    [Required] public string LastName {get;set;}=string.Empty;
    public string Biography {get;set;}=string.Empty;
    public bool IsActive {get;set;}=true;
    public List<int> SpecialtyIds {get;set;}=[];
    public List<int> ServiceIds {get;set;}=[];
}
