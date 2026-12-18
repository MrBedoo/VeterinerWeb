using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;

namespace VetCare.Services;

public class PetService(ApplicationDbContext db)
{
    public Task<List<Pet>> GetOwnedPetsAsync(string ownerId) =>
        db.Pets.Where(x => x.OwnerId == ownerId).OrderBy(x => x.Name).ToListAsync();

    public Task<Pet?> GetOwnedPetAsync(int id, string ownerId) =>
        db.Pets.SingleOrDefaultAsync(x => x.Id == id && x.OwnerId == ownerId);

    public async Task<List<Pet>> SearchOwnedPetsByNameAsync(string ownerId, string name)
    {
        var ownedPets = await db.Pets
            .Where(x => x.OwnerId == ownerId)
            .OrderBy(x => x.Name)
            .ToListAsync();
        return ownedPets
            .Where(x => x.Name.Contains(name, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public Task<bool> CanVeterinarianAccessHealthRecordsAsync(int petId, string veterinarianUserId) =>
        db.Veterinarians.AnyAsync(x =>
            x.UserId == veterinarianUserId &&
            x.IsActive &&
            x.Appointments.Any(appointment => appointment.PetId == petId));

    public async Task<(bool Success, string Error)> CreateAsync(string ownerId, Pet pet)
    {
        Validate(pet, out var error);
        if (error is not null) return (false, error);
        pet.OwnerId = ownerId;
        db.Pets.Add(pet);
        await db.SaveChangesAsync();
        return (true, string.Empty);
    }

    public async Task<(bool Success, string Error)> UpdateOwnedAsync(int id, string ownerId, Pet model)
    {
        var pet = await db.Pets.SingleOrDefaultAsync(x => x.Id == id && x.OwnerId == ownerId);
        if (pet is null) return (false, "Hayvana erişim yetkiniz yok.");
        Validate(model, out var error);
        if (error is not null) return (false, error);
        pet.Name = model.Name.Trim();
        pet.Species = model.Species.Trim();
        pet.Breed = model.Breed.Trim();
        pet.BirthDate = model.BirthDate;
        pet.WeightKg = model.WeightKg;
        await db.SaveChangesAsync();
        return (true, string.Empty);
    }

    public async Task<(bool Success, string Error)> DeleteOwnedAsync(int id, string ownerId)
    {
        var pet = await db.Pets
            .Include(x => x.VaccinationRecords)
            .Include(x => x.Appointments)
            .SingleOrDefaultAsync(x => x.Id == id && x.OwnerId == ownerId);
        if (pet is null) return (false, "Hayvana erişim yetkiniz yok.");
        if (pet.VaccinationRecords.Count > 0 || pet.Appointments.Count > 0)
            return (false, "Aşı veya randevu kaydı bulunan hayvan silinemez.");
        db.Pets.Remove(pet);
        await db.SaveChangesAsync();
        return (true, string.Empty);
    }

    private static void Validate(Pet pet, out string? error)
    {
        if (string.IsNullOrWhiteSpace(pet.Name) || string.IsNullOrWhiteSpace(pet.Species) || string.IsNullOrWhiteSpace(pet.Breed))
        { error = "Ad, tür ve ırk alanları zorunlu."; return; }
        if (pet.BirthDate.HasValue && pet.BirthDate.Value > DateOnly.FromDateTime(DateTime.Today))
        { error = "Hayvanın doğum tarihi gelecekte olamaz."; return; }
        if (pet.WeightKg.HasValue && pet.WeightKg.Value <= 0)
        { error = "Hayvan kilosu sıfır veya negatif olamaz."; return; }
        error = null;
    }
}
