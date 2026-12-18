using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Models.Entities;
using VetCare.Models.Enums;
using VetCare.Services;

namespace VetCare.Tests;

public sealed class AppointmentServiceTests
{
    [Fact]
    public async Task ValidAppointmentIsCreatedAsPending()
    {
        await using var fixture = await Fixture.CreateAsync();
        var start = NextAvailableMonday().AddHours(10);

        var result = await fixture.AppointmentService.CreateAsync(
            fixture.Owner.Id, fixture.Pet.Id, fixture.Veterinarian.Id, fixture.Service.Id, start, "Test");

        Assert.True(result.Success, result.Error);
        Assert.Equal(AppointmentStatus.Pending, result.Appointment!.Status);
        Assert.Equal(start.AddMinutes(45), result.Appointment.EndDateTime);
    }

    [Fact]
    public async Task PastAppointmentIsRejected()
    {
        await using var fixture = await Fixture.CreateAsync();

        var result = await fixture.AppointmentService.CreateAsync(
            fixture.Owner.Id, fixture.Pet.Id, fixture.Veterinarian.Id, fixture.Service.Id,
            DateTime.Now.AddHours(-1), "Geçmiş");

        Assert.False(result.Success);
        Assert.Contains("Geçmiş", result.Error);
    }

    [Fact]
    public async Task OverlappingAppointmentIsRejected()
    {
        await using var fixture = await Fixture.CreateAsync();
        var start = NextAvailableMonday().AddHours(10);
        fixture.Db.Appointments.Add(new Appointment
        {
            PetId = fixture.Pet.Id,
            VeterinarianId = fixture.Veterinarian.Id,
            ServiceId = fixture.Service.Id,
            StartDateTime = start,
            EndDateTime = start.AddMinutes(45),
            DurationMinutes = 45,
            Price = fixture.Service.Price,
            Status = AppointmentStatus.Approved
        });
        await fixture.Db.SaveChangesAsync();

        var result = await fixture.AppointmentService.CreateAsync(
            fixture.Owner.Id, fixture.Pet.Id, fixture.Veterinarian.Id, fixture.Service.Id,
            start.AddMinutes(30), "Çakışan");

        Assert.False(result.Success);
        Assert.Contains("çakış", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CancelledAppointmentDoesNotBlockTheTime()
    {
        await using var fixture = await Fixture.CreateAsync();
        var start = NextAvailableMonday().AddHours(10);
        fixture.Db.Appointments.Add(new Appointment
        {
            PetId = fixture.Pet.Id,
            VeterinarianId = fixture.Veterinarian.Id,
            ServiceId = fixture.Service.Id,
            StartDateTime = start,
            EndDateTime = start.AddMinutes(45),
            DurationMinutes = 45,
            Price = fixture.Service.Price,
            Status = AppointmentStatus.Cancelled
        });
        await fixture.Db.SaveChangesAsync();

        var result = await fixture.AppointmentService.CreateAsync(
            fixture.Owner.Id, fixture.Pet.Id, fixture.Veterinarian.Id, fixture.Service.Id, start, "Yeni");

        Assert.True(result.Success, result.Error);
    }

    [Fact]
    public async Task VeterinarianAvailabilityOutsideWorkingHoursIsRejected()
    {
        await using var fixture = await Fixture.CreateAsync();
        var start = NextAvailableMonday().AddHours(18);

        var result = await fixture.AppointmentService.CreateAsync(
            fixture.Owner.Id, fixture.Pet.Id, fixture.Veterinarian.Id, fixture.Service.Id, start, "Geç saat");

        Assert.False(result.Success);
        Assert.Contains("çalışma", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AppointmentUpdateCannotChangeOwnerOrTargetAnotherOwnersPet()
    {
        await using var fixture = await Fixture.CreateAsync();
        var otherOwner = new ApplicationUser
        {
            Id = "owner-2",
            UserName = "owner2@test.local",
            Email = "owner2@test.local",
            FirstName = "İkinci",
            LastName = "Üye"
        };
        fixture.Db.Users.Add(otherOwner);
        var otherPet = new Pet
        {
            OwnerId = otherOwner.Id,
            Name = "Pamuk",
            Species = "Köpek",
            Breed = "Golden",
            WeightKg = 10m
        };
        fixture.Db.Pets.Add(otherPet);
        await fixture.Db.SaveChangesAsync();

        var start = NextAvailableMonday().AddHours(10);
        var appointment = await fixture.AppointmentService.CreateAsync(
            fixture.Owner.Id, fixture.Pet.Id, fixture.Veterinarian.Id, fixture.Service.Id, start, "Test");
        Assert.True(appointment.Success, appointment.Error);

        var foreignAppointmentUpdate = await fixture.AppointmentService.UpdateAsync(
            otherOwner.Id, appointment.Appointment!.Id, fixture.Pet.Id,
            fixture.Veterinarian.Id, fixture.Service.Id, start.AddHours(2), "Yetkisiz");
        var foreignPetUpdate = await fixture.AppointmentService.UpdateAsync(
            fixture.Owner.Id, appointment.Appointment.Id, otherPet.Id,
            fixture.Veterinarian.Id, fixture.Service.Id, start.AddHours(2), "Yetkisiz");

        Assert.False(foreignAppointmentUpdate.Success);
        Assert.False(foreignPetUpdate.Success);
        var persisted = await fixture.Db.Appointments.SingleAsync(x => x.Id == appointment.Appointment.Id);
        Assert.Equal(fixture.Pet.Id, persisted.PetId);
        Assert.Equal(start, persisted.StartDateTime);
    }

    [Fact]
    public async Task ReschedulingAnApprovedVisitKeepsItsOwnSlotAvailableAndRequiresApprovalAgain()
    {
        await using var fixture = await Fixture.CreateAsync();
        var start = NextAvailableMonday().AddHours(10);
        var result = await fixture.AppointmentService.CreateAsync(fixture.Owner.Id, fixture.Pet.Id,
            fixture.Veterinarian.Id, fixture.Service.Id, start, "");
        var appointment = result.Appointment!;
        appointment.Status = AppointmentStatus.Approved;
        await fixture.Db.SaveChangesAsync();

        var availability = new AvailabilityService(fixture.Db);
        var starts = await availability.GetAvailableStartsAsync(fixture.Veterinarian.Id, fixture.Service.Id, start);
        Assert.DoesNotContain(start, starts);
        var editStarts = await availability.GetAvailableStartsAsync(fixture.Veterinarian.Id, fixture.Service.Id, start, appointment.Id);
        Assert.Contains(start.AddMinutes(15), editStarts);

        var update = await fixture.AppointmentService.UpdateAsync(fixture.Owner.Id, appointment.Id, fixture.Pet.Id,
            fixture.Veterinarian.Id, fixture.Service.Id, start.AddMinutes(15), "");
        Assert.True(update.Success, update.Error);
        await fixture.Db.Entry(appointment).ReloadAsync();
        Assert.Equal(AppointmentStatus.Pending, appointment.Status);
        Assert.Equal(start.AddHours(1), appointment.EndDateTime);
    }

    [Fact]
    public async Task ScheduleChangesAffectBookableSlotsAndProtectExistingVisits()
    {
        await using var fixture = await Fixture.CreateAsync();
        var service = new AvailabilityService(fixture.Db);
        var vetId = fixture.Veterinarian.Id;
        var monday = DayOfWeek.Monday;
        var start = NextAvailableMonday().AddHours(17);
        Assert.Null(await service.ChangeHoursAsync(vetId, null, (monday, new(17, 0), new(18, 0))));
        Assert.NotNull(await service.ChangeHoursAsync(vetId, null, (monday, new(16, 30), new(17, 30))));
        var range = await fixture.Db.VeterinarianAvailabilities.SingleAsync(x => x.StartTime == new TimeOnly(17, 0));
        var visit = await fixture.AppointmentService.CreateAsync(fixture.Owner.Id, fixture.Pet.Id, vetId, fixture.Service.Id, start, "");
        Assert.True(visit.Success, visit.Error);
        Assert.NotNull(await service.ChangeHoursAsync(vetId, range.Id, null));
        Assert.NotNull(await service.ChangeHoursAsync(vetId, range.Id, (monday, new(17, 15), new(18, 0))));
        await fixture.AppointmentService.CancelOwnerAsync(visit.Appointment!.Id, fixture.Owner.Id);
        Assert.Null(await service.ChangeHoursAsync(vetId, range.Id, (monday, new(17, 15), new(18, 0))));
        Assert.Null(await service.ChangeHoursAsync(vetId, range.Id, null));
        Assert.DoesNotContain(start, await service.GetAvailableStartsAsync(vetId, fixture.Service.Id, start));
    }

    private static DateTime NextAvailableMonday()
    {
        var date = DateTime.Today.AddDays(7);
        while (date.DayOfWeek != DayOfWeek.Monday)
        {
            date = date.AddDays(1);
        }
        return date;
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        public ApplicationDbContext Db { get; }
        public AppointmentService AppointmentService { get; }
        public ApplicationUser Owner { get; }
        public Pet Pet { get; }
        public Veterinarian Veterinarian { get; }
        public Service Service { get; }

        private Fixture(
            SqliteConnection connection,
            ApplicationDbContext db,
            ApplicationUser owner,
            Pet pet,
            Veterinarian veterinarian,
            Service service)
        {
            _connection = connection;
            Db = db;
            AppointmentService = new AppointmentService(db);
            Owner = owner;
            Pet = pet;
            Veterinarian = veterinarian;
            Service = service;
        }

        public static async Task<Fixture> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(connection)
                .Options;
            var db = new ApplicationDbContext(options);
            await db.Database.EnsureCreatedAsync();

            var owner = new ApplicationUser
            {
                Id = "owner-1",
                UserName = "owner@test.local",
                Email = "owner@test.local",
                FirstName = "Test",
                LastName = "Üye"
            };
            db.Users.Add(owner);

            var vetUser = new ApplicationUser
            {
                Id = "vet-1",
                UserName = "vet@test.local",
                Email = "vet@test.local",
                FirstName = "Ayşe",
                LastName = "Veteriner"
            };
            db.Users.Add(vetUser);

            var clinic = new Clinic
            {
                Name = "Test Klinik",
                Address = "Test",
                Phone = "000",
                WorkingHours = new List<ClinicWorkingHour>
                {
                    new() { DayOfWeek = DayOfWeek.Monday, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(18, 0) }
                }
            };
            db.Clinics.Add(clinic);
            await db.SaveChangesAsync();

            var veterinarian = new Veterinarian
            {
                UserId = vetUser.Id,
                ClinicId = clinic.Id,
                Biography = "Test",
                IsActive = true
            };
            db.Veterinarians.Add(veterinarian);
            await db.SaveChangesAsync();

            var service = new Service
            {
                ClinicId = clinic.Id,
                Name = "Test hizmeti",
                Description = "Test",
                DurationMinutes = 45,
                Price = 500m,
                IsActive = true
            };
            db.Services.Add(service);
            db.VeterinarianServices.Add(new VeterinarianService
            {
                VeterinarianId = veterinarian.Id,
                Service = service
            });
            db.VeterinarianAvailabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = veterinarian.Id,
                DayOfWeek = DayOfWeek.Monday,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(17, 0)
            });
            await db.SaveChangesAsync();

            var pet = new Pet
            {
                OwnerId = owner.Id,
                Name = "Tarçın",
                Species = "Kedi",
                Breed = "Tekir",
                BirthDate = DateOnly.FromDateTime(DateTime.Today.AddYears(-2)),
                WeightKg = 4m
            };
            db.Pets.Add(pet);
            await db.SaveChangesAsync();

            return new Fixture(connection, db, owner, pet, veterinarian, service);
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}
