using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;
using VetCare.Services;

namespace VetCare.Areas.Veterinarian.Controllers;

[Area("Veterinarian")]
[Authorize(Roles="Veterinarian")]
public class VaccinationsController(ApplicationDbContext db,UserManager<ApplicationUser> users,VaccinationService service):Controller
{
    public async Task<IActionResult> Create()
    {
        var uid=(await users.GetUserAsync(User))!.Id;var vet=await db.Veterinarians.SingleAsync(x=>x.UserId==uid);
        var petIds=await db.Appointments.Where(x=>x.VeterinarianId==vet.Id).Select(x=>x.PetId).Distinct().ToListAsync();
        ViewBag.Pets=await db.Pets.Where(x=>petIds.Contains(x.Id)).Select(x=>new SelectListItem(x.Name,x.Id.ToString())).ToListAsync();
        ViewBag.VetId=vet.Id;
        return View();
    }
    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int petId,string vaccineName,DateOnly vaccinationDate,DateOnly? nextDoseDate,string? notes)
    {
        var uid=(await users.GetUserAsync(User))!.Id;var vet=await db.Veterinarians.SingleAsync(x=>x.UserId==uid);
        var authorized=await db.Appointments.AnyAsync(x=>x.VeterinarianId==vet.Id&&x.PetId==petId);
        if(!authorized)return Forbid();
        var result=await service.CreateAsync(petId,vet.Id,vaccineName,vaccinationDate,nextDoseDate,notes ?? "");
        TempData[result.Success?"Success":"Error"]=result.Success?"Aşı kaydı oluşturuldu.":result.Error;
        return result.Success?RedirectToAction(nameof(Index)):RedirectToAction(nameof(Create));
    }
    public async Task<IActionResult> Index()
    {
        var uid=(await users.GetUserAsync(User))!.Id;var vet=await db.Veterinarians.SingleOrDefaultAsync(x=>x.UserId==uid);
        var appointmentPetIds=await db.Appointments.Where(x=>x.VeterinarianId==vet!.Id).Select(x=>x.PetId).Distinct().ToListAsync();
        var items=await db.VaccinationRecords.Include(x=>x.Pet).Include(x=>x.Veterinarian).Where(x=>appointmentPetIds.Contains(x.PetId)).ToListAsync();
        return View(items);
    }
    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var uid=(await users.GetUserAsync(User))!.Id;
        var record=await db.VaccinationRecords.Include(x=>x.Veterinarian).FirstOrDefaultAsync(x=>x.Id==id&&x.Veterinarian.UserId==uid);
        if(record is null)return Forbid();
        var result=await service.DeleteAsync(id);TempData[result.Success?"Success":"Error"]=result.Success?"Aşı kaydı silindi.":result.Error;
        return RedirectToAction(nameof(Index));
    }
}
