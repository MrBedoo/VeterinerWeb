using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;
using VetCare.Models.Enums;
using VetCare.Services;

namespace VetCare.Areas.Veterinarian.Controllers;

[Area("Veterinarian")]
[Authorize(Roles="Veterinarian")]
public class AppointmentsController(ApplicationDbContext db,UserManager<ApplicationUser> users,AppointmentService service):Controller
{
    private async Task<Models.Entities.Veterinarian?> VetAsync()
    {
        var user = await users.GetUserAsync(User);
        return await db.Veterinarians.SingleOrDefaultAsync(x => x.UserId == user!.Id);
    }
    public async Task<IActionResult> Index()
    {
        var vet=await VetAsync(); if(vet is null)return Forbid();
        var items=await db.Appointments.Include(x=>x.Pet).Include(x=>x.Service).Include(x=>x.ExaminationNote).Where(x=>x.VeterinarianId==vet.Id).OrderByDescending(x=>x.StartDateTime).ToListAsync();
        return View(items);
    }
    public async Task<IActionResult> Details(int id)
    {
        var vet=await VetAsync();var item=await db.Appointments.Include(x=>x.Pet).Include(x=>x.Service).Include(x=>x.ExaminationNote).FirstOrDefaultAsync(x=>x.Id==id&&x.VeterinarianId==vet!.Id);
        return item is null?Forbid():View(item);
    }
    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id,AppointmentStatus status,string? rejectionReason)
    {
        var result=await service.ChangeStatusAsync(id,status,rejectionReason,(await users.GetUserAsync(User))!.Id,false);
        TempData[result.Success?"Success":"Error"]=result.Success?"Randevu durumu güncellendi.":result.Error;
        return RedirectToAction(nameof(Index));
    }
}
