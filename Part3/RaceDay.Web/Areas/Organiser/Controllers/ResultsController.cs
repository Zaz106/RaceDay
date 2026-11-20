using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Infrastructure;
using RaceDay.Web.Models.Api;
using RaceDay.Web.Models.Forms;
using RaceDay.Web.Models.ViewModels;
using RaceDay.Web.Services;

namespace RaceDay.Web.Areas.Organiser.Controllers;

public partial class ResultsController(RaceDayApiClient api) : OrganiserController(api)
{
    [GeneratedRegex(@"^(\d{1,2}):([0-5]\d):([0-5]\d)$")]
    private static partial Regex FinishTimePattern();

    public async Task<IActionResult> Index(int? eventId)
    {
        var events = await MyEventsAsync();
        var selected = Own(events, eventId);
        var rows = new List<EnrolmentRow>();
        var defaultTotal = 0;
        if (selected is not null)
        {
            var enrolments = Take(await Api.EventEnrolmentsAsync(selected.EventId), []);
            var results = Take(await Api.EventResultsAsync(selected.EventId), []);
            var byEnrolment = results.ToDictionary(r => r.EnrolmentId);
            rows = enrolments.Where(e => e.Status != EnrolmentStatus.Cancelled)
                .Select(e => new EnrolmentRow { Enrolment = e, Result = byEnrolment.GetValueOrDefault(e.EnrolmentId) }).ToList();
            defaultTotal = results.Count > 0 ? results.Max(r => r.TotalFinishers) : rows.Count;
        }
        return View(new ResultsEntryViewModel
        {
            Picker = Picker("Results", "Results", "Choose an event to capture finish times and positions.", selected?.EventId, events),
            Event = selected, EventFinished = selected is not null && Display.IsPast(selected.EventDate), Rows = rows, DefaultTotal = defaultTotal
        });
    }

    [HttpPost]
    public async Task<IActionResult> Save(ResultForm form)
    {
        var back = RedirectToAction(nameof(Index), new { eventId = form.EventId });
        if (!ModelState.IsValid)
        {
            Failure(string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Distinct()));
            return back;
        }

        var match = FinishTimePattern().Match(form.FinishTime.Trim());
        if (!match.Success || int.Parse(match.Groups[1].Value) > 23)
        {
            Failure("Enter the finish time as h:mm:ss, for example 1:45:30.");
            return back;
        }
        var time = new TimeSpan(int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value), int.Parse(match.Groups[3].Value));
        if (time <= TimeSpan.Zero) { Failure("The finish time must be greater than zero."); return back; }
        if (form.FinishPosition > form.TotalFinishers) { Failure("The finishing position cannot be higher than the total number of finishers."); return back; }

        var payload = new ResultPayload(time, form.FinishPosition, form.TotalFinishers);
        var result = form.ResultId is { } id
            ? await Api.UpdateResultAsync(id, payload)
            : await Api.CreateResultAsync(form.EnrolmentId, payload);

        if (result.Ok)
            Success($"{result.Value.ParticipantName}: {Display.FinishTime(result.Value.FinishTime)}, {Display.Position(result.Value.FinishPosition, result.Value.TotalFinishers)}. Published.");
        else Failure(result.Conflict ? "A result has already been captured for this entry. Reload the page to edit it." : result.Error!);
        return back;
    }
}
