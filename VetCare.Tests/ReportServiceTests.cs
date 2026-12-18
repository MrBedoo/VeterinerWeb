using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;
using VetCare.Models.Enums;
using VetCare.Services;

namespace VetCare.Tests;

public sealed class ReportServiceTests
{
    [Fact]
    public async Task ServiceReportAggregatesInSqliteAndCountsCompletedRevenue()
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
            Email = "owner@test.local"
        };
        var veterinarianUser = new ApplicationUser
        {
            Id = "vet-1",
            UserName = "vet@test.local",
            Email = "vet@test.local"
        };
        var clinic = new Clinic { Name = "Test Klinik" };
        var service = new VetCare.Models.Entities.Service
        {
            Clinic = clinic,
            Name = "Genel muayene",
            DurationMinutes = 30,
            Price = 500m
        };
        var veterinarian = new Veterinarian
        {
            User = veterinarianUser,
            Clinic = clinic
        };
        var pet = new Pet
        {
            Owner = owner,
            Name = "Tarçın",
            Species = "Kedi",
            Breed = "Tekir"
        };
        var visitDay = new DateTime(2027, 1, 4, 10, 0, 0);
        db.Appointments.AddRange(
            new Appointment
            {
                Pet = pet,
                Veterinarian = veterinarian,
                Service = service,
                StartDateTime = visitDay,
                EndDateTime = visitDay.AddMinutes(30),
                Price = 500m,
                Status = AppointmentStatus.Completed
            },
            new Appointment
            {
                Pet = pet,
                Veterinarian = veterinarian,
                Service = service,
                StartDateTime = visitDay.AddDays(1),
                EndDateTime = visitDay.AddDays(1).AddMinutes(30),
                Price = 500m,
                Status = AppointmentStatus.Cancelled
            });
        await db.SaveChangesAsync();

        var report = await new ReportService(db).GetServicesReportAsync(
            DateOnly.FromDateTime(visitDay), DateOnly.FromDateTime(visitDay.AddDays(1)));

        var row = Assert.Single(report);
        Assert.Equal(2, row.TotalAppointments);
        Assert.Equal(1, row.CompletedAppointments);
        Assert.Equal(1, row.CancelledAppointments);
        Assert.Equal(500m, row.CompletedRevenue);
    }
}
