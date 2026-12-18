using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;

namespace VetCare.Controllers;

[Authorize(Roles = "Member")]
public class HealthController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index(int? petId)
    {
        var ownerId = (await userManager.GetUserAsync(User))!.Id;
        var pets = await db.Pets.Where(x => x.OwnerId == ownerId).OrderBy(x => x.Name).ToListAsync();
        var selected = petId.HasValue
            ? await db.Pets.SingleOrDefaultAsync(x => x.Id == petId.Value && x.OwnerId == ownerId)
            : pets.FirstOrDefault();
        if (selected is null)
        {
            ViewBag.Pets = pets;
            ViewBag.Selected = (Pet?)null;
            ViewBag.Vaccinations = Array.Empty<VaccinationRecord>();
            ViewBag.Examinations = Array.Empty<Models.Entities.Appointment>();
            ViewBag.Today = DateOnly.FromDateTime(DateTime.Today);
            return View();
        }

        var vaccinations = await db.VaccinationRecords
            .Include(x => x.Veterinarian).ThenInclude(x => x.User)
            .Where(x => x.PetId == selected.Id).OrderByDescending(x => x.VaccinationDate).ToListAsync();
        var examinations = await db.Appointments.Include(x => x.ExaminationNote).Include(x => x.Veterinarian).ThenInclude(x => x.User)
            .Where(x => x.PetId == selected.Id && x.ExaminationNote != null)
            .OrderByDescending(x => x.StartDateTime).ToListAsync();
        ViewBag.Pets = pets;
        ViewBag.Selected = selected;
        ViewBag.Vaccinations = vaccinations;
        ViewBag.Examinations = examinations;
        ViewBag.Today = DateOnly.FromDateTime(DateTime.Today);
        return View();
    }
}
