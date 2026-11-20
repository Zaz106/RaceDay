using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Models.Api;
using RaceDay.Web.Models.ViewModels;
using RaceDay.Web.Services;

namespace RaceDay.Web.Areas.Participant.Controllers;

public class HomeController(RaceDayApiClient api) : ParticipantController(api)
{
    public async Task<IActionResult> Index(int? type, string? location, DateOnly? date)
    {
        if (type is { } t && !EventTypes.IsValid(t)) type = null;
        var events = Take(await Api.ListEventsAsync(date, type, location, upcoming: true), []);

        // Mark events the participant has already entered. This is a convenience, so a failure here is not shown.
        var mine = await Api.MyEnrolmentsAsync();
        var statuses = mine.Ok ? mine.Value.ToDictionary(e => e.EventId, e => e.Status) : [];

        return View(new ParticipantHomeViewModel
        {
            Events = events, EntryStatuses = statuses, Type = type,
            Location = string.IsNullOrWhiteSpace(location) ? null : location.Trim(), Date = date
        });
    }
}
