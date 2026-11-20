using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RaceDay.Api.Models;
namespace RaceDay.Api.Data;
public static class DemoSeeder
{
    // Dates are relative to "now" so the demo always has both upcoming events and finished events awaiting results.
    private static DateTime In(int days, int hour) => DateTime.SpecifyKind(DateTime.UtcNow.Date.AddDays(days).AddHours(hour), DateTimeKind.Utc);

    public static async Task SeedAsync(RaceDayDbContext db, IPasswordHasher<User> hasher, string password)
    {
        if (await db.Users.AnyAsync()) throw new InvalidOperationException("Demo seeding requires an empty database; existing data is never overwritten.");
        await using var transaction = await db.Database.BeginTransactionAsync();
        var users = new[] {
            new User { FirstName = "Themba", LastName = "Nkosi", Email = "themba.nkosi@raceday.co.za", Role = "Organiser", PhoneNumber = "0821234567" },
            new User { FirstName = "Anja", LastName = "van der Merwe", Email = "anja.vdm@raceday.co.za", Role = "Organiser", PhoneNumber = "0839876543" },
            new User { FirstName = "Sipho", LastName = "Dlamini", Email = "sipho.dlamini@gmail.com", Role = "Participant", PhoneNumber = "0731122334" },
            new User { FirstName = "Kayla", LastName = "Botha", Email = "kayla.botha@gmail.com", Role = "Participant", PhoneNumber = "0645566778" }
        };
        foreach (var user in users) user.PasswordHash = hasher.HashPassword(user, password);
        db.Users.AddRange(users);
        await db.SaveChangesAsync();
        var events = new[] {
            new RaceEvent { OrganiserId = users[0].UserId, EventTypeId = 1, Name = "Joburg City Marathon", Description = "Annual road marathon through the Johannesburg CBD.", EventDate = In(21, 6), Location = "Johannesburg, Gauteng", DistanceKm = 42.2m },
            new RaceEvent { OrganiserId = users[0].UserId, EventTypeId = 3, Name = "Highveld Cycle Classic", Description = "Scenic cycling route across the Highveld.", EventDate = In(-30, 7), Location = "Benoni, Gauteng", DistanceKm = 94.7m },
            new RaceEvent { OrganiserId = users[1].UserId, EventTypeId = 2, Name = "Durban Beachfront Fun Walk", Description = "Community charity walk along the Durban promenade.", EventDate = In(10, 7), Location = "Durban, KwaZulu-Natal", DistanceKm = 5m },
            new RaceEvent { OrganiserId = users[1].UserId, EventTypeId = 1, Name = "Pretoria Trail Run", Description = "Rolling single-track through the Magaliesberg foothills.", EventDate = In(45, 6), Location = "Pretoria, Gauteng", DistanceKm = 21.1m },
            new RaceEvent { OrganiserId = users[0].UserId, EventTypeId = 3, Name = "Cape Town Sunrise Ride", Description = "Early-morning coastal cycle from Sea Point to Muizenberg.", EventDate = In(60, 5), Location = "Cape Town, Western Cape", DistanceKm = 55m },
            new RaceEvent { OrganiserId = users[1].UserId, EventTypeId = 1, Name = "Umhlanga 10K", Description = "Flat, fast 10 km along the Umhlanga promenade.", EventDate = In(-14, 6), Location = "Umhlanga, KwaZulu-Natal", DistanceKm = 10m }
        };
        db.Events.AddRange(events);
        await db.SaveChangesAsync();
        var categories = new[] {
            new Category { EventId = events[0].EventId, Name = "Open", MinAge = 18, MaxAge = 99, DistanceKm = 42.2m },
            new Category { EventId = events[0].EventId, Name = "Under 20", MinAge = 15, MaxAge = 19, DistanceKm = 42.2m },
            new Category { EventId = events[1].EventId, Name = "94km Race", MinAge = 18, MaxAge = 99, DistanceKm = 94.7m },
            new Category { EventId = events[1].EventId, Name = "47km Half Route", MinAge = 18, MaxAge = 99, DistanceKm = 47m },
            new Category { EventId = events[2].EventId, Name = "Family Walk", MinAge = 0, MaxAge = 99, DistanceKm = 5m },
            new Category { EventId = events[3].EventId, Name = "21km Open", MinAge = 18, MaxAge = 99, DistanceKm = 21.1m },
            new Category { EventId = events[3].EventId, Name = "10km Fun Run", MinAge = 12, MaxAge = 99, DistanceKm = 10m },
            new Category { EventId = events[4].EventId, Name = "55km Ride", MinAge = 18, MaxAge = 99, DistanceKm = 55m },
            new Category { EventId = events[5].EventId, Name = "Open", MinAge = 14, MaxAge = 99, DistanceKm = 10m },
            new Category { EventId = events[5].EventId, Name = "Masters 40+", MinAge = 40, MaxAge = 99, DistanceKm = 10m }
        };
        db.Categories.AddRange(categories);
        await db.SaveChangesAsync();
        var entries = new[] {
            new Enrolment { ParticipantId = users[2].UserId, EventId = events[0].EventId, CategoryId = categories[0].CategoryId },
            new Enrolment { ParticipantId = users[3].UserId, EventId = events[1].EventId, CategoryId = categories[2].CategoryId },
            new Enrolment { ParticipantId = users[2].UserId, EventId = events[2].EventId, CategoryId = categories[4].CategoryId, Status = "Pending" },
            new Enrolment { ParticipantId = users[2].UserId, EventId = events[1].EventId, CategoryId = categories[3].CategoryId },
            new Enrolment { ParticipantId = users[2].UserId, EventId = events[5].EventId, CategoryId = categories[8].CategoryId },
            new Enrolment { ParticipantId = users[3].UserId, EventId = events[5].EventId, CategoryId = categories[8].CategoryId },
            new Enrolment { ParticipantId = users[3].UserId, EventId = events[3].EventId, CategoryId = categories[5].CategoryId, Status = "Cancelled" },
            new Enrolment { ParticipantId = users[3].UserId, EventId = events[0].EventId, CategoryId = categories[0].CategoryId, Status = "Pending" }
        };
        db.Enrolments.AddRange(entries);
        await db.SaveChangesAsync();
        // Highveld Cycle Classic (finished) has two published results; Umhlanga 10K (finished) is left for the Organiser to capture.
        db.Results.AddRange(
            new RaceResult { EnrolmentId = entries[1].EnrolmentId, FinishTime = new(3, 45, 12), FinishPosition = 58, TotalFinishers = 412 },
            new RaceResult { EnrolmentId = entries[3].EnrolmentId, FinishTime = new(2, 11, 40), FinishPosition = 171, TotalFinishers = 301 });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
