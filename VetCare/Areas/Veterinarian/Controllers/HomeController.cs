using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VetCare.Areas.Veterinarian.Controllers;

[Area("Veterinarian")]
[Authorize(Roles = "Veterinarian")]
public class HomeController : Controller
{
    public IActionResult Index() => View();
}
