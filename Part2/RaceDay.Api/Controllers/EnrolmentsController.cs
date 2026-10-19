using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.Api.Contracts;
using RaceDay.Api.Data;
using RaceDay.Api.Models;
namespace RaceDay.Api.Controllers;
public class EnrolmentsController(RaceDayDbContext db) : ApiController
{
    /// <summary>Enter an upcoming event in one of its categories as the logged-in Participant. Duplicate or cancelled prior entries return 409.</summary>
    [Authorize(Roles = "Participant"), HttpPost("api/events/{eventId:int}/enrolments"), ProducesResponseType<EnrolmentResponse>(201), ProducesResponseType(404), ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Create(int eventId, EnrolmentRequest request)
    {
        var ev = await db.Events.FindAsync(eventId);
        if (ev is null || !await db.Categories.AnyAsync(c => c.CategoryId == request.CategoryId && c.EventId == eventId)) return NotFound();
        if (ev.EventDate <= DateTime.UtcNow) return Failure(400, "Enrolment closes when the event starts.");
        if (await db.Enrolments.AnyAsync(e => e.EventId == eventId && e.ParticipantId == CurrentUserId))
            return Failure(409, "Already enrolled in this event.");
        var entry = new Enrolment { EventId = eventId, CategoryId = request.CategoryId, ParticipantId = CurrentUserId };
        db.Enrolments.Add(entry);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Mine), null, await db.Enrolments.Where(e => e.EnrolmentId == entry.EnrolmentId).Select(EnrolmentResponse.Projection).SingleAsync());
    }
    /// <summary>List only your own enrolments, including cancelled entries and their event/category details.</summary>
    [Authorize(Roles = "Participant"), HttpGet("api/enrolments/me"), ProducesResponseType<List<EnrolmentResponse>>(200)]
    public async Task<IActionResult> Mine() => Ok(await db.Enrolments.Where(e => e.ParticipantId == CurrentUserId)
        .OrderByDescending(e => e.EnrolmentDate).Select(EnrolmentResponse.Projection).ToListAsync());
    /// <summary>View all participants, chosen categories and statuses for an event you own.</summary>
    [Authorize(Roles = "Organiser"), HttpGet("api/events/{eventId:int}/enrolments"), ProducesResponseType<List<EnrolmentResponse>>(200), ProducesResponseType(404)]
    public async Task<IActionResult> ForEvent(int eventId)
    {
        var ev = await db.Events.FindAsync(eventId);
        if (ev is null) return NotFound();
        if (ev.OrganiserId != CurrentUserId) return Forbid();
        return Ok(await db.Enrolments.Where(e => e.EventId == eventId).OrderBy(e => e.EnrolmentId).Select(EnrolmentResponse.Projection).ToListAsync());
    }
    /// <summary>Cancel your own entry while retaining its history. An entry with a recorded result returns 409.</summary>
    [Authorize(Roles = "Participant"), HttpDelete("api/enrolments/{id:int}"), ProducesResponseType(204), ProducesResponseType(404), ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Cancel(int id)
    {
        var entry = await db.Enrolments.FindAsync(id);
        if (entry is null) return NotFound();
        if (entry.ParticipantId != CurrentUserId) return Forbid();
        if (await db.Results.AnyAsync(r => r.EnrolmentId == id)) return Failure(409, "An entry with a result cannot be cancelled.");
        entry.Status = "Cancelled";
        await db.SaveChangesAsync();
        return NoContent();
    }
}
