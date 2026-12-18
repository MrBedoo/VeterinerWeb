using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;
using VetCare.Models.Enums;

namespace VetCare.Areas.Veterinarian.Controllers;

[Area("Veterinarian")]
[Authorize(Roles = "Veterinarian")]
public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    public HomeController(ApplicationDbContext db, UserManager<ApplicationUser> users){_db=db;_users=users;}
    public async Task<IActionResult> Index()
    {
        var user=await _users.GetUserAsync(User);
        var vet=await _db.Veterinarians.SingleOrDefaultAsync(x=>x.UserId==user!.Id);
        if(vet is null) return View();
        ViewBag.AppointmentCount=await _db.Appointments.CountAsync(x=>x.VeterinarianId==vet.Id);
        ViewBag.PendingCount=await _db.Appointments.CountAsync(x=>x.VeterinarianId==vet.Id&&x.Status==AppointmentStatus.Pending);
        ViewBag.TodayCount=await _db.Appointments.CountAsync(x=>x.VeterinarianId==vet.Id&&x.StartDateTime.Date==DateTime.Today);
        return View();
    }
}
