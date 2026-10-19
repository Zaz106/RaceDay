using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.Api.Contracts;
using RaceDay.Api.Data;
using RaceDay.Api.Models;
namespace RaceDay.Api.Controllers;
[Route("api/events")]
public class EventsController(RaceDayDbContext db) : ApiController
{
    /// <summary>Browse events publicly; optionally filter by UTC calendar date, type ID (1 Run, 2 Walk, 3 Cycle) and location substring.</summary>
    [HttpGet, ProducesResponseType<List<EventResponse>>(200)]
    public async Task<IActionResult> List(DateOnly? date, int? type, string? location)
    {
        var query = db.Events.AsNoTracking();
        if (date.HasValue)
        {
            var start = date.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(e => e.EventDate >= start);
            if (date.Value != DateOnly.MaxValue)
            {
                var end = start.AddDays(1);
                query = query.Where(e => e.EventDate < end);
            }
        }
        if (type.HasValue) query = query.Where(e => e.EventTypeId == type);
        if (!string.IsNullOrWhiteSpace(location)) query = query.Where(e => e.Location.Contains(location));
        return Ok(await query.OrderBy(e => e.EventDate).Select(EventResponse.Projection).ToListAsync());
    }
    /// <summary>View a single event publicly.</summary>
    [HttpGet("{id:int}"), ProducesResponseType<EventResponse>(200), ProducesResponseType(404)]
    public async Task<IActionResult> Get(int id)
    {
        var result = await db.Events.Where(e => e.EventId == id).Select(EventResponse.Projection).SingleOrDefaultAsync();
        return result is null ? NotFound() : Ok(result);
    }
    /// <summary>Create an event owned by the logged-in Organiser.</summary>
    [Authorize(Roles = "Organiser"), HttpPost, ProducesResponseType<EventResponse>(201)]
    public async Task<IActionResult> Create(EventRequest request)
    {
        var ev = new RaceEvent { OrganiserId = CurrentUserId };
        Apply(ev, request);
        db.Events.Add(ev);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = ev.EventId },
            await db.Events.Where(e => e.EventId == ev.EventId).Select(EventResponse.Projection).SingleAsync());
    }
    /// <summary>Update your own event. Other organisers receive 403.</summary>
    [Authorize(Roles = "Organiser"), HttpPut("{id:int}"), ProducesResponseType<EventResponse>(200), ProducesResponseType(404), ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Update(int id, EventRequest request)
    {
        var ev = await db.Events.FindAsync(id);
        if (ev is null) return NotFound();
        if (ev.OrganiserId != CurrentUserId) return Forbid();
        // A result must not become attached to an event moved into the future.
        if (UtcDate(request.EventDate) >= DateTime.UtcNow &&
            await db.Results.AnyAsync(r => r.Enrolment.EventId == id))
            return Failure(409, "An event with results cannot be moved into the future.");
        Apply(ev, request);
        await db.SaveChangesAsync();
        return await Get(id);
    }
    /// <summary>Delete your own event and its categories. Enrolment history prevents deletion (409).</summary>
    [Authorize(Roles = "Organiser"), HttpDelete("{id:int}"), ProducesResponseType(204), ProducesResponseType(404), ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Delete(int id)
    {
        var ev = await db.Events.FindAsync(id);
        if (ev is null) return NotFound();
        if (ev.OrganiserId != CurrentUserId) return Forbid();
        if (await db.Enrolments.AnyAsync(e => e.EventId == id)) return Failure(409, "Event has enrolment history.");
        db.Events.Remove(ev);
        await db.SaveChangesAsync();
        return NoContent();
    }
    private static void Apply(RaceEvent ev, EventRequest r)
    {
        ev.Name = r.Name.Trim(); ev.Description = r.Description?.Trim();
        ev.EventDate = UtcDate(r.EventDate);
        ev.Location = r.Location.Trim(); ev.DistanceKm = r.DistanceKm; ev.EventTypeId = r.EventTypeId;
    }
    private static DateTime UtcDate(DateTime date) => date.Kind == DateTimeKind.Unspecified
        ? DateTime.SpecifyKind(date, DateTimeKind.Utc) : date.ToUniversalTime();
}
