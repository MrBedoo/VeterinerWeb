using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.DTOs;
using VetCare.Models.Entities;
using VetCare.Services;

namespace VetCare.Controllers.Api;

[ApiController]
[Route("api/pets")]
public sealed class PetsController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    PetService petService,
    VaccinationService vaccinationService) : ControllerBase
{
    [HttpGet("{id:int}/vaccinations")]
    [Authorize]
    public async Task<IActionResult> Vaccinations(int id)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var pet = await db.Pets.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (pet is null) return NotFound();

        var isOwner = pet.OwnerId == user.Id;
        var isAuthorizedVeterinarian = await petService.CanVeterinarianAccessHealthRecordsAsync(id, user.Id);
        if (!isOwner && !isAuthorizedVeterinarian && !User.IsInRole("Admin"))
            return NotFound();

        var records = await vaccinationService.GetForPetAsync(id);
        var dto = records.Select(x => new VaccinationDto(
            x.VaccineName,
            x.VaccinationDate.ToString("yyyy-MM-dd"),
            x.NextDoseDate?.ToString("yyyy-MM-dd"),
            x.Veterinarian.User is null ? null : $"{x.Veterinarian.User.FirstName} {x.Veterinarian.User.LastName}",
            x.Notes)).ToList();
        return Ok(new PetVaccinationDto(pet.Id, pet.Name, dto));
    }
}
