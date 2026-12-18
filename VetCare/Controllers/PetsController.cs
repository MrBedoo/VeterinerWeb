using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetCare.Models.Entities;
using VetCare.Services;
using VetCare.ViewModels;

namespace VetCare.Controllers;

[Authorize(Roles = "Member")]
public class PetsController(
    PetService petService,
    UserManager<ApplicationUser> userManager) : Controller
{
    private async Task<string> OwnerIdAsync() => (await userManager.GetUserAsync(User))!.Id;

    public async Task<IActionResult> Index()
    {
        return View(await petService.GetOwnedPetsAsync(await OwnerIdAsync()));
    }

    public IActionResult Create() => View(new PetFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        if (model.BirthDate.HasValue && model.BirthDate.Value.Date > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.BirthDate), "Hayvanın doğum tarihi gelecekte olamaz.");
            return View(model);
        }
        var pet = new Pet
        {
            Name = model.Name,
            Species = model.Species,
            Breed = model.Breed,
            BirthDate = model.BirthDate.HasValue ? DateOnly.FromDateTime(model.BirthDate.Value) : null,
            WeightKg = model.WeightKg
        };
        var result = await petService.CreateAsync(await OwnerIdAsync(), pet);
        if (!result.Success) { ModelState.AddModelError(string.Empty, result.Error); return View(model); }
        TempData["Success"] = "Evcil hayvan eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var pet = await petService.GetOwnedPetAsync(id, await OwnerIdAsync());
        return pet is null ? Forbid() : View(pet);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var pet = await petService.GetOwnedPetAsync(id, await OwnerIdAsync());
        if (pet is null) return Forbid();
        return View(new PetFormViewModel
        {
            Id = pet.Id, Name = pet.Name, Species = pet.Species, Breed = pet.Breed,
            BirthDate = pet.BirthDate.HasValue ? pet.BirthDate.Value.ToDateTime(TimeOnly.MinValue) : null,
            WeightKg = pet.WeightKg
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PetFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var pet = new Pet
        {
            Name = model.Name,
            Species = model.Species,
            Breed = model.Breed,
            BirthDate = model.BirthDate.HasValue ? DateOnly.FromDateTime(model.BirthDate.Value) : null,
            WeightKg = model.WeightKg
        };
        var result = await petService.UpdateOwnedAsync(model.Id, await OwnerIdAsync(), pet);
        if (!result.Success) { ModelState.AddModelError(string.Empty, result.Error); return View(model); }
        TempData["Success"] = "Evcil hayvan güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var pet = await petService.GetOwnedPetAsync(id, await OwnerIdAsync());
        return pet is null ? Forbid() : View(pet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await petService.DeleteOwnedAsync(id, await OwnerIdAsync());
        if (!result.Success) { TempData["Error"] = result.Error; return RedirectToAction(nameof(Index)); }
        TempData["Success"] = "Evcil hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }
}
