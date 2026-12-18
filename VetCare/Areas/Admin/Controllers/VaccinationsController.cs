using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Services;

namespace VetCare.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles="Admin")]
public class VaccinationsController(ApplicationDbContext db,VaccinationService service):Controller
{
    public async Task<IActionResult> Index()=>View(await db.VaccinationRecords.Include(x=>x.Pet).Include(x=>x.Veterinarian).ThenInclude(x=>x.User).OrderByDescending(x=>x.VaccinationDate).ToListAsync());
    public async Task<IActionResult> Create()
    {
        ViewBag.Pets=await db.Pets.Select(x=>new SelectListItem(x.Name,x.Id.ToString())).ToListAsync();
        ViewBag.Vets=await db.Veterinarians.Include(x=>x.User).Select(x=>new SelectListItem(x.User.FirstName+" "+x.User.LastName,x.Id.ToString())).ToListAsync();
        return View();
    }
    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int petId,int veterinarianId,string vaccineName,DateOnly vaccinationDate,DateOnly? nextDoseDate,string? notes)
    {
        var result=await service.CreateAsync(petId,veterinarianId,vaccineName,vaccinationDate,nextDoseDate,notes??"");
        if(!result.Success){TempData["Error"]=result.Error;return RedirectToAction(nameof(Create));}
        TempData["Success"]="Aşı kaydı oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result=await service.DeleteAsync(id);TempData[result.Success?"Success":"Error"]=result.Success?"Aşı kaydı silindi.":result.Error;
        return RedirectToAction(nameof(Index));
    }
}
