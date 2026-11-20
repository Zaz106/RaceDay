using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Infrastructure;
using RaceDay.Web.Models.ViewModels;
using RaceDay.Web.Services;

namespace RaceDay.Web.Areas.Participant.Controllers;

public class EventsController(RaceDayApiClient api) : ParticipantController(api)
{
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ev = await Api.GetEventAsync(id);
        if (!ev.Ok)
        {
            Failure(ev.Status == 404 ? "That event could not be found. It may have been removed." : ev.Error!);
            return RedirectToAction("Index", "Home");
        }

        var categories = Take(await Api.ListCategoriesAsync(id), []);
        var mine = await Api.MyEnrolmentsAsync();
        var results = Display.IsPast(ev.Value.EventDate) ? Take(await Api.EventResultsAsync(id), []) : [];

        return View(new ParticipantEventDetailViewModel
        {
            Event = ev.Value, Categories = categories, Results = results,
            MyEntry = mine.Ok ? mine.Value.FirstOrDefault(e => e.EventId == id) : null
        });
    }

    [HttpPost]
    public async Task<IActionResult> Enrol(int id, int categoryId)
    {
        if (categoryId <= 0)
        {
            Failure("Choose a category before entering.");
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await Api.EnrolAsync(id, categoryId);
        if (!result.Ok)
        {
            Failure(result.Conflict ? "You have already entered this event." : result.Error!);
            return RedirectToAction(nameof(Details), new { id });
        }

        // The API records the enrolment immediately, so My Events already shows it.
        Success($"You are entered in {result.Value.EventName} ({result.Value.CategoryName}). Status: {result.Value.Status}.");
        return RedirectToAction("Index", "Enrolments");
    }
}
