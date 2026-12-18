using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;

namespace VetCare.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles="Admin")]
public class ClinicController(ApplicationDbContext db):Controller
{
    public async Task<IActionResult> Index()
    {
        var clinic=await db.Clinics.Include(x=>x.WorkingHours).FirstAsync();
        return View(clinic);
    }
    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateInfo(int id,string name,string address,string phone,string description)
    {
        var clinic=await db.Clinics.FindAsync(id);if(clinic is null)return NotFound();
        if(string.IsNullOrWhiteSpace(name)||string.IsNullOrWhiteSpace(address)) {TempData["Error"]="Klinik adı ve adresi zorunlu.";return RedirectToAction(nameof(Index));}
        clinic.Name=name.Trim();clinic.Address=address.Trim();clinic.Phone=phone?.Trim()??"";clinic.Description=description?.Trim()??"";
        await db.SaveChangesAsync();TempData["Success"]="Klinik bilgileri güncellendi.";return RedirectToAction(nameof(Index));
    }
    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateHours(int id,bool isClosed,string startTime,string endTime)
    {
        var hour=await db.ClinicWorkingHours.FindAsync(id);if(hour is null)return NotFound();
        if(!isClosed&&(!TimeOnly.TryParse(startTime,out var start)||!TimeOnly.TryParse(endTime,out var end)||start>=end))
        {TempData["Error"]="Geçersiz çalışma aralığı.";return RedirectToAction(nameof(Index));}
        hour.IsClosed=isClosed;
        hour.StartTime=isClosed?TimeOnly.MinValue:TimeOnly.Parse(startTime);
        hour.EndTime=isClosed?TimeOnly.MinValue:TimeOnly.Parse(endTime);
        await db.SaveChangesAsync();TempData["Success"]="Çalışma saati güncellendi.";return RedirectToAction(nameof(Index));
    }
}
