using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Infrastructure;
using RaceDay.Web.Models.Api;
using RaceDay.Web.Models.ViewModels;
using RaceDay.Web.Services;

namespace RaceDay.Web.Areas.Organiser.Controllers;

/// <summary>Every Organiser page requires an Organiser session; anything else is redirected before the action runs.</summary>
[Area("Organiser"), RequireRole(SessionUser.Organiser)]
public abstract class OrganiserController(RaceDayApiClient api) : RaceDayController(api)
{
    protected async Task<List<OrganiserEventDto>> MyEventsAsync() => Take(await Api.MyEventsAsync(), []);

    protected static EventPickerModel Picker(string controller, string heading, string hint, int? selectedId, List<OrganiserEventDto> events) =>
        new(controller, heading, hint, selectedId, events);

    /// <summary>Finds the chosen event among the Organiser's own events so one Organiser can never open another's event by editing the URL.</summary>
    protected OrganiserEventDto? Own(List<OrganiserEventDto> events, int? eventId)
    {
        if (eventId is null) return null;
        var found = events.FirstOrDefault(e => e.EventId == eventId);
        if (found is null) ViewData["Error"] ??= "That event could not be found among your events.";
        return found;
    }
}
