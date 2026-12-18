using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;
using VetCare.Services;

namespace VetCare.Tests;

public sealed class PetServiceTests
{
    [Fact]
    public async Task SearchOwnedPetsMatchesAccentedNamesRegardlessOfAsciiCase()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var owner = new ApplicationUser
        {
            Id = "owner-1",
            UserName = "owner@test.local",
            Email = "owner@test.local",
            FirstName = "Test",
            LastName = "Owner"
        };
        db.Users.Add(owner);
        db.Pets.Add(new Pet
        {
            OwnerId = owner.Id,
            Name = "Tarçın",
            Species = "Kedi",
            Breed = "Tekir"
        });
        await db.SaveChangesAsync();

        var service = new PetService(db);
        var matches = await service.SearchOwnedPetsByNameAsync(owner.Id, "tarçın");

        Assert.Single(matches);
        Assert.Equal("Tarçın", matches[0].Name);
    }
}
