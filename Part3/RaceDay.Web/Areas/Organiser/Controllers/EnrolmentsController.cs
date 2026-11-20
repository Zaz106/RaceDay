using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Models.ViewModels;
using RaceDay.Web.Services;

namespace RaceDay.Web.Areas.Organiser.Controllers;

public class EnrolmentsController(RaceDayApiClient api) : OrganiserController(api)
{
    public async Task<IActionResult> Index(int? eventId)
    {
        var events = await MyEventsAsync();
        var selected = Own(events, eventId);
        var enrolments = selected is null ? [] : Take(await Api.EventEnrolmentsAsync(selected.EventId), []);
        return View(new OrganiserEnrolmentsViewModel
        {
            Picker = Picker("Enrolments", "Enrolments", "Choose an event to see who has entered.", selected?.EventId, events),
            Event = selected, Enrolments = enrolments
        });
    }
}
