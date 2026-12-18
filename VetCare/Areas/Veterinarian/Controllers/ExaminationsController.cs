using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;
using VetCare.Services;

namespace VetCare.Areas.Veterinarian.Controllers;

[Area("Veterinarian")]
[Authorize(Roles="Veterinarian")]
public class ExaminationsController(ApplicationDbContext db,UserManager<ApplicationUser> users,ExaminationService service):Controller
{
    public async Task<IActionResult> Create(int appointmentId)
    {
        var uid=(await users.GetUserAsync(User))!.Id;
        var appointment=await db.Appointments.Include(x=>x.Pet).Include(x=>x.Veterinarian).Include(x=>x.ExaminationNote).FirstOrDefaultAsync(x=>x.Id==appointmentId&&x.Veterinarian.UserId==uid);
        if(appointment is null)return Forbid();
        if(appointment.ExaminationNote is not null)return RedirectToAction("Edit",new{id=appointment.ExaminationNote.Id});
        ViewBag.Appointment=appointment;return View();
    }
    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int appointmentId,string symptoms,string diagnosis,string treatment,string recommendations)
    {
        var result=await service.CreateAsync(appointmentId,(await users.GetUserAsync(User))!.Id,symptoms,diagnosis,treatment,recommendations);
        if(!result.Success){TempData["Error"]=result.Error;return RedirectToAction(nameof(Create),new{appointmentId});}
        TempData["Success"]="Muayene notu kaydedildi.";return RedirectToAction("Details","Appointments",new{area="Veterinarian",id=appointmentId});
    }
    public async Task<IActionResult> Edit(int id)
    {
        var uid=(await users.GetUserAsync(User))!.Id;
        var note=await db.ExaminationNotes.Include(x=>x.Appointment).ThenInclude(x=>x.Veterinarian).FirstOrDefaultAsync(x=>x.Id==id&&x.Appointment.Veterinarian.UserId==uid);
        return note is null?Forbid():View(note);
    }
    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,string symptoms,string diagnosis,string treatment,string recommendations)
    {
        var result=await service.UpdateAsync(id,(await users.GetUserAsync(User))!.Id,symptoms,diagnosis,treatment,recommendations);
        if(!result.Success){TempData["Error"]=result.Error;return RedirectToAction(nameof(Edit),new{id});}
        TempData["Success"]="Muayene notu güncellendi.";return RedirectToAction("Index","Appointments");
    }
}
