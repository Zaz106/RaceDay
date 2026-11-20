using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RaceDay.Api.Models;
namespace RaceDay.Api.Data;
public static class DemoSeeder
{
    // Dates are relative to "now" so the demo always has upcoming events, finished events with results and one finished event awaiting results.
    private static DateTime In(int days, int hour) => DateTime.SpecifyKind(DateTime.UtcNow.Date.AddDays(days).AddHours(hour), DateTimeKind.Utc);

    public static async Task SeedAsync(RaceDayDbContext db, IPasswordHasher<User> hasher, string password)
    {
        if (await db.Users.AnyAsync()) throw new InvalidOperationException("Demo seeding requires an empty database; existing data is never overwritten.");
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Organisers
        var themba = Person("Themba", "Nkosi", "themba.nkosi@raceday.co.za", "Organiser", "0821234567");
        var anja = Person("Anja", "van der Merwe", "anja.vdm@raceday.co.za", "Organiser", "0839876543");
        // Participants
        var sipho = Person("Sipho", "Dlamini", "sipho.dlamini@gmail.com", "Participant", "0731122334");
        var kayla = Person("Kayla", "Botha", "kayla.botha@gmail.com", "Participant", "0645566778");
        var lerato = Person("Lerato", "Mokoena", "lerato.mokoena@gmail.com", "Participant", "0712345678");
        var pieter = Person("Pieter", "Joubert", "pieter.joubert@gmail.com", "Participant", "0823456789");
        var ayesha = Person("Ayesha", "Patel", "ayesha.patel@gmail.com", "Participant", "0834567890");
        var thabo = Person("Thabo", "Molefe", "thabo.molefe@gmail.com", "Participant", "0765432109");
        var nomvula = Person("Nomvula", "Khumalo", "nomvula.khumalo@gmail.com", "Participant", "0798765432");
        var ruan = Person("Ruan", "Steyn", "ruan.steyn@gmail.com", "Participant", "0612233445");
        var users = new[] { themba, anja, sipho, kayla, lerato, pieter, ayesha, thabo, nomvula, ruan };
        foreach (var user in users) user.PasswordHash = hasher.HashPassword(user, password);
        db.Users.AddRange(users);
        await db.SaveChangesAsync();

        // Events: 1 Run, 2 Walk, 3 Cycle
        var joburg = Event(themba, 1, "Joburg City Marathon", "The classic 42.2 km through the Johannesburg CBD, Soweto and back to the finish at the Wanderers.", In(21, 4), "Johannesburg, Gauteng", 42.2m);
        var highveld = Event(themba, 3, "Highveld Cycle Classic", "A fast road race across the open Highveld with a shorter half route for newer riders.", In(-30, 5), "Benoni, Gauteng", 94.7m);
        var capeRide = Event(themba, 3, "Cape Town Sunrise Ride", "Early-morning coastal ride from Sea Point to Muizenberg with views of Table Mountain.", In(60, 4), "Cape Town, Western Cape", 55m);
        var soweto = Event(themba, 1, "Soweto Heritage 10K", "A community 10 km past Vilakazi Street and the Hector Pieterson Memorial.", In(-60, 5), "Soweto, Gauteng", 10m);
        var sandton = Event(themba, 2, "Sandton Spring Walk", "A relaxed charity walk through Sandton's parks. Bring the whole family.", In(35, 6), "Sandton, Gauteng", 8m);
        var stellenbosch = Event(themba, 1, "Stellenbosch Wine Route Half", "Rolling 21.1 km through the vineyards of the Stellenbosch wine route.", In(-7, 5), "Stellenbosch, Western Cape", 21.1m);
        var durban = Event(anja, 2, "Durban Beachfront Fun Walk", "Community charity walk along the Golden Mile promenade.", In(10, 5), "Durban, KwaZulu-Natal", 5m);
        var pretoria = Event(anja, 1, "Pretoria Trail Run", "Rolling single-track through the Magaliesberg foothills.", In(45, 4), "Pretoria, Gauteng", 21.1m);
        var umhlanga = Event(anja, 1, "Umhlanga 10K", "Flat, fast 10 km along the Umhlanga promenade and lighthouse.", In(-14, 4), "Umhlanga, KwaZulu-Natal", 10m);
        var pmb = Event(anja, 3, "Pietermaritzburg Charity Ride", "A 60 km ride through the KZN Midlands raising funds for local schools.", In(-45, 5), "Pietermaritzburg, KwaZulu-Natal", 60m);
        var ballito = Event(anja, 1, "Ballito Coastal 15K", "A new coastal run on the Dolphin Coast. Categories will be announced soon.", In(28, 4), "Ballito, KwaZulu-Natal", 15m);
        var midlands = Event(anja, 2, "Midlands Meander Walk", "A scenic 12 km walk between craft stops on the Midlands Meander.", In(90, 6), "Howick, KwaZulu-Natal", 12m);
        db.Events.AddRange(joburg, highveld, capeRide, soweto, sandton, stellenbosch, durban, pretoria, umhlanga, pmb, ballito, midlands);
        await db.SaveChangesAsync();

        // Categories (Ballito deliberately has none so categories can be added live)
        var joburgOpen = Cat(joburg, "Open", 18, 39, 42.2m); var joburgU20 = Cat(joburg, "Under 20", 15, 19, 42.2m); var joburgMasters = Cat(joburg, "Masters 40+", 40, null, 42.2m);
        var highveldFull = Cat(highveld, "94km Race", 18, null, 94.7m); var highveldHalf = Cat(highveld, "47km Half Route", 16, null, 47m);
        var capeFull = Cat(capeRide, "55km Ride", 18, null, 55m); var capeShort = Cat(capeRide, "25km Fun Ride", 12, null, 25m);
        var sowetoOpen = Cat(soweto, "Open", 14, 39, 10m); var sowetoMasters = Cat(soweto, "Masters 40+", 40, null, 10m);
        var sandtonFamily = Cat(sandton, "Family Walk", null, null, 8m);
        var stellHalf = Cat(stellenbosch, "21km Half Marathon", 18, null, 21.1m); var stellTen = Cat(stellenbosch, "10km Run", 12, null, 10m);
        var durbanFamily = Cat(durban, "Family Walk", null, null, 5m);
        var pretoriaHalf = Cat(pretoria, "21km Trail", 18, null, 21.1m); var pretoriaTen = Cat(pretoria, "10km Trail", 12, null, 10m);
        var umhlangaOpen = Cat(umhlanga, "Open", 14, 39, 10m); var umhlangaMasters = Cat(umhlanga, "Masters 40+", 40, null, 10m);
        var pmbFull = Cat(pmb, "60km Ride", 18, null, 60m); var pmbShort = Cat(pmb, "30km Ride", 14, null, 30m);
        var midlandsWalk = Cat(midlands, "Open Walk", null, null, 12m);
        db.Categories.AddRange(joburgOpen, joburgU20, joburgMasters, highveldFull, highveldHalf, capeFull, capeShort, sowetoOpen, sowetoMasters,
            sandtonFamily, stellHalf, stellTen, durbanFamily, pretoriaHalf, pretoriaTen, umhlangaOpen, umhlangaMasters, pmbFull, pmbShort, midlandsWalk);
        await db.SaveChangesAsync();

        // Enrolments. Sandton Spring Walk has none so it can be deleted live.
        var entries = new List<Enrolment>();
        Enrolment Enter(User who, RaceEvent ev, Category cat, string status = "Confirmed", int daysBefore = 20)
        {
            var entry = new Enrolment { ParticipantId = who.UserId, EventId = ev.EventId, CategoryId = cat.CategoryId, Status = status, EnrolmentDate = ev.EventDate.AddDays(-daysBefore) < DateTime.UtcNow ? ev.EventDate.AddDays(-daysBefore) : DateTime.UtcNow.AddDays(-2) };
            entries.Add(entry);
            return entry;
        }
        // Upcoming
        Enter(sipho, joburg, joburgOpen); Enter(kayla, joburg, joburgOpen, "Pending"); Enter(lerato, joburg, joburgOpen); Enter(thabo, joburg, joburgMasters);
        Enter(nomvula, joburg, joburgU20); Enter(ruan, joburg, joburgOpen, "Cancelled"); Enter(pieter, joburg, joburgMasters, "Pending");
        Enter(sipho, durban, durbanFamily, "Pending"); Enter(ayesha, durban, durbanFamily); Enter(nomvula, durban, durbanFamily); Enter(lerato, durban, durbanFamily);
        Enter(kayla, pretoria, pretoriaHalf, "Cancelled"); Enter(pieter, pretoria, pretoriaHalf); Enter(ruan, pretoria, pretoriaTen);
        Enter(pieter, capeRide, capeFull); Enter(kayla, capeRide, capeShort);
        Enter(ayesha, midlands, midlandsWalk, "Pending");
        // Finished with results
        var hvSipho = Enter(sipho, highveld, highveldHalf); var hvKayla = Enter(kayla, highveld, highveldFull); var hvPieter = Enter(pieter, highveld, highveldFull);
        var hvRuan = Enter(ruan, highveld, highveldFull); var hvThabo = Enter(thabo, highveld, highveldHalf);
        var swSipho = Enter(sipho, soweto, sowetoOpen); var swKayla = Enter(kayla, soweto, sowetoOpen); var swLerato = Enter(lerato, soweto, sowetoOpen);
        var swThabo = Enter(thabo, soweto, sowetoMasters); var swNomvula = Enter(nomvula, soweto, sowetoOpen); Enter(ayesha, soweto, sowetoOpen, "Cancelled");
        var stSipho = Enter(sipho, stellenbosch, stellHalf); var stAyesha = Enter(ayesha, stellenbosch, stellTen); var stRuan = Enter(ruan, stellenbosch, stellHalf);
        var stLerato = Enter(lerato, stellenbosch, stellHalf);
        var pmbSipho = Enter(sipho, pmb, pmbShort); var pmbKayla = Enter(kayla, pmb, pmbFull); var pmbPieter = Enter(pieter, pmb, pmbFull); var pmbNomvula = Enter(nomvula, pmb, pmbShort);
        // Finished, results not captured yet (Organiser Anja captures these live)
        Enter(sipho, umhlanga, umhlangaOpen); Enter(kayla, umhlanga, umhlangaOpen); Enter(lerato, umhlanga, umhlangaOpen); Enter(pieter, umhlanga, umhlangaMasters);
        Enter(ayesha, umhlanga, umhlangaOpen); Enter(thabo, umhlanga, umhlangaMasters, "Cancelled");
        db.Enrolments.AddRange(entries);
        await db.SaveChangesAsync();

        RaceResult Result(Enrolment e, int h, int m, int s, int position, int total) =>
            new() { EnrolmentId = e.EnrolmentId, FinishTime = new(h, m, s), FinishPosition = position, TotalFinishers = total };
        db.Results.AddRange(
            Result(hvKayla, 3, 45, 12, 58, 412), Result(hvPieter, 3, 21, 5, 22, 412), Result(hvRuan, 4, 2, 48, 133, 412),
            Result(hvSipho, 2, 11, 40, 171, 301), Result(hvThabo, 2, 34, 9, 240, 301),
            Result(swSipho, 0, 48, 31, 212, 1245), Result(swKayla, 0, 52, 17, 389, 1245), Result(swLerato, 0, 41, 2, 64, 1245),
            Result(swThabo, 0, 55, 44, 18, 207), Result(swNomvula, 1, 3, 26, 701, 1245),
            Result(stSipho, 1, 49, 55, 47, 312), Result(stRuan, 1, 38, 20, 19, 312), Result(stLerato, 2, 4, 11, 96, 312), Result(stAyesha, 0, 57, 8, 31, 188),
            Result(pmbSipho, 1, 12, 36, 54, 160), Result(pmbKayla, 2, 18, 44, 39, 225), Result(pmbPieter, 2, 1, 9, 12, 225), Result(pmbNomvula, 1, 26, 50, 97, 160));
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static User Person(string first, string last, string email, string role, string phone) =>
        new() { FirstName = first, LastName = last, Email = email, Role = role, PhoneNumber = phone };

    private static RaceEvent Event(User organiser, int type, string name, string description, DateTime date, string location, decimal km) =>
        new() { OrganiserId = organiser.UserId, EventTypeId = type, Name = name, Description = description, EventDate = date, Location = location, DistanceKm = km };

    private static Category Cat(RaceEvent ev, string name, int? minAge, int? maxAge, decimal km) =>
        new() { EventId = ev.EventId, Name = name, MinAge = minAge, MaxAge = maxAge, DistanceKm = km };
}
