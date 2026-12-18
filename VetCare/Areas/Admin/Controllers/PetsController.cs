using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;

namespace VetCare.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles="Admin")]
public class PetsController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()=>View(await db.Pets.Include(x=>x.Owner).OrderBy(x=>x.Name).ToListAsync());
    public async Task<IActionResult> Details(int id)
    {
        var pet=await db.Pets.Include(x=>x.Owner).Include(x=>x.VaccinationRecords).Include(x=>x.Appointments).FirstOrDefaultAsync(x=>x.Id==id);
        return pet is null?NotFound():View(pet);
    }
}
