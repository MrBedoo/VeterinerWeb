using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Enums;

namespace VetCare.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;
    public HomeController(ApplicationDbContext db) => _db = db;
    public async Task<IActionResult> Index()
    {
        ViewBag.VeterinarianCount = await _db.Veterinarians.CountAsync();
        ViewBag.MemberCount = await _db.UserRoles
            .Join(_db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
            .CountAsync(x => x == "Member");
        ViewBag.PetCount = await _db.Pets.CountAsync();
        ViewBag.AppointmentCount = await _db.Appointments.CountAsync();
        ViewBag.PendingCount = await _db.Appointments.CountAsync(x => x.Status == AppointmentStatus.Pending);
        return View();
    }
}
