using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.Api.Contracts;
using RaceDay.Api.Data;
using RaceDay.Api.Models;
namespace RaceDay.Api.Controllers;
public class CategoriesController(RaceDayDbContext db) : ApiController
{
    /// <summary>Browse age or distance categories for an event publicly.</summary>
    [HttpGet("api/events/{eventId:int}/categories"), ProducesResponseType<List<CategoryResponse>>(200), ProducesResponseType(404)]
    public async Task<IActionResult> List(int eventId)
    {
        if (!await db.Events.AnyAsync(e => e.EventId == eventId)) return NotFound();
        var categories = await db.Categories.AsNoTracking().Where(c => c.EventId == eventId).OrderBy(c => c.CategoryId).ToListAsync();
        return Ok(categories.Select(CategoryResponse.From));
    }
    /// <summary>Add a category to your own event. Optional age bounds must be ordered; optional distance must be positive.</summary>
    [Authorize(Roles = "Organiser"), HttpPost("api/events/{eventId:int}/categories"), ProducesResponseType<CategoryResponse>(201), ProducesResponseType(404)]
    public async Task<IActionResult> Create(int eventId, CategoryRequest request)
    {
        var ev = await db.Events.FindAsync(eventId);
        if (ev is null) return NotFound();
        if (ev.OrganiserId != CurrentUserId) return Forbid();
        var category = new Category { EventId = eventId };
        Apply(category, request);
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(List), new { eventId }, CategoryResponse.From(category));
    }
    /// <summary>Update a category belonging to your own event.</summary>
    [Authorize(Roles = "Organiser"), HttpPut("api/categories/{id:int}"), ProducesResponseType<CategoryResponse>(200), ProducesResponseType(404)]
    public async Task<IActionResult> Update(int id, CategoryRequest request)
    {
        var category = await db.Categories.Include(c => c.Event).SingleOrDefaultAsync(c => c.CategoryId == id);
        if (category is null) return NotFound();
        if (category.Event.OrganiserId != CurrentUserId) return Forbid();
        Apply(category, request);
        await db.SaveChangesAsync();
        return Ok(CategoryResponse.From(category));
    }
    /// <summary>Delete a category of your own event. Categories referenced by enrolments return 409.</summary>
    [Authorize(Roles = "Organiser"), HttpDelete("api/categories/{id:int}"), ProducesResponseType(204), ProducesResponseType(404), ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await db.Categories.Include(c => c.Event).SingleOrDefaultAsync(c => c.CategoryId == id);
        if (category is null) return NotFound();
        if (category.Event.OrganiserId != CurrentUserId) return Forbid();
        if (await db.Enrolments.AnyAsync(e => e.CategoryId == id)) return Failure(409, "Category has enrolment history.");
        db.Categories.Remove(category);
        await db.SaveChangesAsync();
        return NoContent();
    }
    private static void Apply(Category c, CategoryRequest r)
    {
        c.Name = r.Name.Trim(); c.MinAge = r.MinAge; c.MaxAge = r.MaxAge; c.DistanceKm = r.DistanceKm;
    }
}
