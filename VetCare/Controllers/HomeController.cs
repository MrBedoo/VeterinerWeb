using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models;

namespace VetCare.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Clinic = await db.Clinics
            .Include(x => x.WorkingHours)
            .AsNoTracking()
            .FirstOrDefaultAsync();
        ViewBag.Services = await db.Services
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync();
        ViewBag.Veterinarians = await db.Veterinarians
            .Include(x => x.User)
            .Include(x => x.VeterinarianSpecialties).ThenInclude(x => x.Specialty)
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.User.FirstName)
            .ToListAsync();
        return View();
    }

    [Authorize(Roles = "Member")]
    public IActionResult Member()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
