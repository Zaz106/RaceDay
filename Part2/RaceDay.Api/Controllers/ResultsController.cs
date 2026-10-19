using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.Api.Contracts;
using RaceDay.Api.Data;
using RaceDay.Api.Models;
namespace RaceDay.Api.Controllers;
public class ResultsController(RaceDayDbContext db) : ApiController
{
    /// <summary>Capture a result after your event for a non-cancelled enrolment. One result per entry; duplicates return 409.</summary>
    [Authorize(Roles = "Organiser"), HttpPost("api/enrolments/{enrolmentId:int}/results"), ProducesResponseType<ResultResponse>(201), ProducesResponseType(404), ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Create(int enrolmentId, ResultRequest request)
    {
        var entry = await db.Enrolments.Include(e => e.Event).SingleOrDefaultAsync(e => e.EnrolmentId == enrolmentId);
        if (entry is null) return NotFound();
        if (entry.Event.OrganiserId != CurrentUserId) return Forbid();
        if (entry.Event.EventDate >= DateTime.UtcNow || entry.Status == "Cancelled")
            return Failure(400, "Results require a past event and a non-cancelled entry.");
        if (await db.Results.AnyAsync(r => r.EnrolmentId == enrolmentId)) return Failure(409, "Result already captured.");
        var result = new RaceResult { EnrolmentId = enrolmentId };
        Apply(result, request);
        db.Results.Add(result);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(ForEvent), new { eventId = entry.EventId }, await ResultResponseFor(result.ResultId));
    }
    /// <summary>Correct a recorded result for an event you own.</summary>
    [Authorize(Roles = "Organiser"), HttpPut("api/results/{id:int}"), ProducesResponseType<ResultResponse>(200), ProducesResponseType(404)]
    public async Task<IActionResult> Update(int id, ResultRequest request)
    {
        var result = await db.Results.Include(r => r.Enrolment).ThenInclude(e => e.Event).SingleOrDefaultAsync(r => r.ResultId == id);
        if (result is null) return NotFound();
        if (result.Enrolment.Event.OrganiserId != CurrentUserId) return Forbid();
        Apply(result, request);
        await db.SaveChangesAsync();
        return Ok(await ResultResponseFor(id));
    }
    /// <summary>View only your personal result history, with event, date, category, finish time, position and total finishers.</summary>
    [Authorize(Roles = "Participant"), HttpGet("api/results/me"), ProducesResponseType<List<ResultResponse>>(200)]
    public async Task<IActionResult> Mine() => Ok(await db.Results.Where(r => r.Enrolment.ParticipantId == CurrentUserId)
        .OrderByDescending(r => r.Enrolment.Event.EventDate).Select(ResultResponse.Projection).ToListAsync());
    /// <summary>Browse published results for an event publicly, ordered by finishing position.</summary>
    [HttpGet("api/events/{eventId:int}/results"), ProducesResponseType<List<ResultResponse>>(200), ProducesResponseType(404)]
    public async Task<IActionResult> ForEvent(int eventId)
    {
        if (!await db.Events.AnyAsync(e => e.EventId == eventId)) return NotFound();
        return Ok(await db.Results.Where(r => r.Enrolment.EventId == eventId).OrderBy(r => r.FinishPosition).Select(ResultResponse.Projection).ToListAsync());
    }
    private Task<ResultResponse> ResultResponseFor(int id) => db.Results.Where(r => r.ResultId == id).Select(ResultResponse.Projection).SingleAsync();
    private static void Apply(RaceResult r, ResultRequest request)
    {
        r.FinishTime = request.FinishTime; r.FinishPosition = request.FinishPosition; r.TotalFinishers = request.TotalFinishers;
    }
}

