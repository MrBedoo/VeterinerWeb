using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;
using VetCare.Services;
using VetCare.ViewModels;

namespace VetCare.Controllers;

[Authorize(Roles = "Admin,Veterinarian")]
public class VaccinationsController(ApplicationDbContext db, VaccinationService service) : Controller
{
    private Task<VaccinationRecord?> EditableRecordAsync(int id)
    {
        var records = db.VaccinationRecords.Include(x => x.Pet).AsQueryable();
        if (!User.IsInRole("Admin"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            records = records.Where(x => x.Veterinarian.UserId == userId);
        }
        return records.SingleOrDefaultAsync(x => x.Id == id);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var record = await EditableRecordAsync(id);
        if (record is null) return NotFound();
        ViewBag.PetName = record.Pet.Name;
        return View(new VaccinationEditViewModel
        {
            VaccineName = record.VaccineName,
            VaccinationDate = record.VaccinationDate,
            NextDoseDate = record.NextDoseDate,
            Notes = record.Notes
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationEditViewModel model)
    {
        var record = await EditableRecordAsync(id);
        if (record is null) return NotFound();
        if (ModelState.IsValid && model.VaccinationDate is DateOnly date)
        {
            var result = await service.UpdateAsync(id, record.PetId, record.VeterinarianId,
                model.VaccineName, date, model.NextDoseDate, model.Notes ?? string.Empty);
            if (result.Success)
            {
                TempData["Success"] = "Aşı kaydı güncellendi.";
                return RedirectToAction("Index", "Vaccinations", new { area = User.IsInRole("Admin") ? "Admin" : "Veterinarian" });
            }
            ModelState.AddModelError(string.Empty, result.Error);
        }
        ViewBag.PetName = record.Pet.Name;
        return View(model);
    }
}
