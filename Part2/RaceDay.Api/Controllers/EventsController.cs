using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.Api.Contracts;
using RaceDay.Api.Data;
using RaceDay.Api.Models;
using RaceDay.Api.Storage;
namespace RaceDay.Api.Controllers;
[Route("api/events")]
public class EventsController(RaceDayDbContext db, IImageStorage storage) : ApiController
{
    /// <summary>Browse events publicly; optionally filter by UTC calendar date, type ID (1 Run, 2 Walk, 3 Cycle), location substring, and upcoming=true to hide events that have already started.</summary>
    [HttpGet, ProducesResponseType<List<EventResponse>>(200)]
    public async Task<IActionResult> List(DateOnly? date, int? type, string? location, bool upcoming = false)
    {
        var query = db.Events.AsNoTracking();
        if (upcoming) { var now = DateTime.UtcNow; query = query.Where(e => e.EventDate >= now); }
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
    /// <summary>List only the events you own, each with enrolment, category and result counts for the Organiser dashboard.</summary>
    [Authorize(Roles = "Organiser"), HttpGet("mine"), ProducesResponseType<List<OrganiserEventResponse>>(200)]
    public async Task<IActionResult> Mine()
    {
        var me = CurrentUserId;
        return Ok(await db.Events.AsNoTracking().Where(e => e.OrganiserId == me).OrderBy(e => e.EventDate)
            .Select(e => new OrganiserEventResponse(e.EventId, e.Name, e.EventDate, e.Location, e.DistanceKm, e.EventType.Name, e.BannerImageUrl,
                db.Enrolments.Count(x => x.EventId == e.EventId && x.Status != "Cancelled"),
                db.Enrolments.Count(x => x.EventId == e.EventId && x.Status == "Pending"),
                db.Categories.Count(c => c.EventId == e.EventId),
                db.Results.Count(r => r.Enrolment.EventId == e.EventId))).ToListAsync());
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
        await storage.DeleteAsync(ev.BannerImageUrl, HttpContext.RequestAborted);
        return NoContent();
    }
    /// <summary>Upload or replace the banner image (JPG, PNG or WEBP, max 5 MB) of your own event. The file is stored in Azure Blob Storage and its URL saved on the event.</summary>
    [Authorize(Roles = "Organiser"), HttpPost("{id:int}/banner"), Consumes("multipart/form-data"),
     ProducesResponseType<EventResponse>(200), ProducesResponseType(404), ProducesResponseType<ProblemDetails>(503)]
    public async Task<IActionResult> UploadBanner(int id, IFormFile file, CancellationToken ct)
    {
        var ev = await db.Events.FindAsync([id], ct);
        if (ev is null) return NotFound();
        if (ev.OrganiserId != CurrentUserId) return Forbid();
        var (url, error) = await ImageUploads.StoreAsync(this, storage, file, "banners", ct);
        if (error is not null) return error;
        var previous = ev.BannerImageUrl;
        ev.BannerImageUrl = url;
        try { await db.SaveChangesAsync(CancellationToken.None); }
        catch { await storage.DeleteAsync(url, CancellationToken.None); throw; }
        await storage.DeleteAsync(previous, CancellationToken.None);
        return await Get(id);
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
