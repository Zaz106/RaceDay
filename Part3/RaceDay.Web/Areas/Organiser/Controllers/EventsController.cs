using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Infrastructure;
using RaceDay.Web.Models.Api;
using RaceDay.Web.Models.Forms;
using RaceDay.Web.Models.ViewModels;
using RaceDay.Web.Services;

namespace RaceDay.Web.Areas.Organiser.Controllers;

public class EventsController(RaceDayApiClient api) : OrganiserController(api)
{
    public async Task<IActionResult> Index() => View(new EventListViewModel { Events = await MyEventsAsync() });

    [HttpGet]
    public IActionResult Create() => View("Form", new EventFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(EventForm form)
    {
        var vm = new EventFormViewModel { Form = form };
        if (!Validate(form)) return View("Form", vm);

        var created = await Api.CreateEventAsync(ToPayload(form));
        if (!created.Ok)
        {
            ModelState.AddModelError("", created.Error!);
            return View("Form", vm);
        }

        if (form.Banner is { Length: > 0 })
        {
            var banner = await Api.UploadBannerAsync(created.Value.EventId, form.Banner);
            if (!banner.Ok)
            {
                // The event exists; send the Organiser to Edit so they can retry only the image.
                Failure($"\"{created.Value.Name}\" was created, but the banner could not be saved: {banner.Error}");
                return RedirectToAction(nameof(Edit), new { id = created.Value.EventId });
            }
        }
        Success($"\"{created.Value.Name}\" has been created. Add categories so participants can enter.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var ev = await LoadOwnAsync(id);
        if (ev is null) return RedirectToAction(nameof(Index));
        return View("Form", ToViewModel(ev));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, EventForm form)
    {
        var vm = new EventFormViewModel { Form = form, EventId = id, CurrentBannerUrl = await CurrentBannerAsync(id) };
        if (!Validate(form)) return View("Form", vm);

        var updated = await Api.UpdateEventAsync(id, ToPayload(form));
        if (!updated.Ok)
        {
            ModelState.AddModelError("", updated.Error!);
            return View("Form", vm);
        }

        if (form.Banner is { Length: > 0 })
        {
            var banner = await Api.UploadBannerAsync(id, form.Banner);
            if (!banner.Ok)
            {
                Failure($"Your changes were saved, but the banner could not be uploaded: {banner.Error}");
                return RedirectToAction(nameof(Edit), new { id });
            }
        }
        Success($"\"{updated.Value.Name}\" has been updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await Api.DeleteEventAsync(id);
        if (result.Ok) Success("The event has been deleted.");
        else Failure(result.Conflict ? "This event already has entries or results, so it cannot be deleted." : result.Error!);
        return RedirectToAction(nameof(Index));
    }

    private bool Validate(EventForm form)
    {
        var banner = ImageRules.Check(form.Banner, required: false);
        if (banner is not null) ModelState.AddModelError("Form.Banner", banner);
        if (form.DistanceKm is { } km && decimal.Round(km, 2) != km) ModelState.AddModelError("Form.DistanceKm", "Use at most two decimal places.");
        return ModelState.IsValid;
    }

    // The form is entered in South African time; the API stores UTC.
    private static EventPayload ToPayload(EventForm f) =>
        new(f.Name.Trim(), string.IsNullOrWhiteSpace(f.Description) ? null : f.Description.Trim(),
            Display.FromSastToUtc(f.EventDate!.Value), f.Location.Trim(), f.DistanceKm!.Value, f.EventTypeId);

    private static EventFormViewModel ToViewModel(EventDto ev) => new()
    {
        EventId = ev.EventId,
        CurrentBannerUrl = ev.BannerImageUrl,
        Form = new EventForm
        {
            Name = ev.Name, Description = ev.Description, EventDate = Display.ToSast(ev.EventDate),
            Location = ev.Location, DistanceKm = ev.DistanceKm, EventTypeId = ev.EventTypeId
        }
    };

    private async Task<EventDto?> LoadOwnAsync(int id)
    {
        var result = await Api.GetEventAsync(id);
        if (!result.Ok) { Failure(result.Status == 404 ? "That event could not be found." : result.Error!); return null; }
        if (result.Value.OrganiserId != CurrentUser!.UserId) { Failure("You can only edit events that you created."); return null; }
        return result.Value;
    }

    private async Task<string?> CurrentBannerAsync(int id)
    {
        var result = await Api.GetEventAsync(id);
        return result.Ok ? result.Value.BannerImageUrl : null;
    }
}
