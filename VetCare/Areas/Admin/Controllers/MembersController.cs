using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;

namespace VetCare.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles="Admin")]
public class MembersController(ApplicationDbContext db, UserManager<Models.Entities.ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index()
    {
        var members=new List<Models.Entities.ApplicationUser>();
        foreach(var user in await db.Users.ToListAsync())
            if(await users.IsInRoleAsync(user,"Member")) members.Add(user);
        return View(members);
    }
}
