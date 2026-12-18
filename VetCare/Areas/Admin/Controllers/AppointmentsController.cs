using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Enums;
using VetCare.Services;

namespace VetCare.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class AppointmentsController(ApplicationDbContext db, AppointmentService service) : Controller
{
    public async Task<IActionResult> Index(AppointmentStatus? status)
    {
        var query = db.Appointments.Include(x=>x.Pet).Include(x=>x.Veterinarian).ThenInclude(x=>x.User).Include(x=>x.Service).AsQueryable();
        if(status.HasValue) query=query.Where(x=>x.Status==status.Value);
        return View(await query.OrderByDescending(x=>x.StartDateTime).ToListAsync());
    }
    public async Task<IActionResult> Details(int id)
    {
        var item=await db.Appointments.Include(x=>x.Pet).Include(x=>x.Veterinarian).ThenInclude(x=>x.User).Include(x=>x.Service).Include(x=>x.ExaminationNote).FirstOrDefaultAsync(x=>x.Id==id);
        return item is null?NotFound():View(item);
    }
    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, AppointmentStatus status, string? rejectionReason)
    {
        var result=await service.ChangeStatusAsync(id,status,rejectionReason,null,true);
        TempData[result.Success?"Success":"Error"]=result.Success?"Randevu durumu güncellendi.":result.Error;
        return RedirectToAction(nameof(Index));
    }
    [HttpPost][ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result=await service.DeleteAsync(id);
        TempData[result.Success?"Success":"Error"]=result.Success?"Randevu silindi.":result.Error;
        return RedirectToAction(nameof(Index));
    }
}
