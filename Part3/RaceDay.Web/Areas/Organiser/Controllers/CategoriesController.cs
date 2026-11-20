using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Models.Api;
using RaceDay.Web.Models.Forms;
using RaceDay.Web.Models.ViewModels;
using RaceDay.Web.Services;

namespace RaceDay.Web.Areas.Organiser.Controllers;

public class CategoriesController(RaceDayApiClient api) : OrganiserController(api)
{
    [HttpGet]
    public async Task<IActionResult> Index(int? eventId, int? edit) => View(await BuildAsync(eventId, new CategoryForm(), edit, null));

    [HttpPost]
    public async Task<IActionResult> Create(int eventId, [Bind(Prefix = "NewCategory")] CategoryForm form)
    {
        if (ModelState.IsValid && !AgesOrdered(form)) ModelState.AddModelError("NewCategory.MinAge", "Minimum age cannot exceed maximum age.");
        if (!ModelState.IsValid) return View("Index", await BuildAsync(eventId, form, null, null));

        var result = await Api.CreateCategoryAsync(eventId, ToPayload(form));
        if (!result.Ok)
        {
            ModelState.AddModelError("", result.Error!);
            return View("Index", await BuildAsync(eventId, form, null, null));
        }
        Success($"Category \"{result.Value.Name}\" added.");
        return RedirectToAction(nameof(Index), new { eventId });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int eventId, int id, [Bind(Prefix = "Editing")] CategoryForm form)
    {
        if (ModelState.IsValid && !AgesOrdered(form)) ModelState.AddModelError("Editing.MinAge", "Minimum age cannot exceed maximum age.");
        if (!ModelState.IsValid) return View("Index", await BuildAsync(eventId, new CategoryForm(), id, form));

        var result = await Api.UpdateCategoryAsync(id, ToPayload(form));
        if (!result.Ok)
        {
            ModelState.AddModelError("", result.Error!);
            return View("Index", await BuildAsync(eventId, new CategoryForm(), id, form));
        }
        Success($"Category \"{result.Value.Name}\" updated.");
        return RedirectToAction(nameof(Index), new { eventId });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int eventId, int id)
    {
        var result = await Api.DeleteCategoryAsync(id);
        if (result.Ok) Success("The category has been removed.");
        else Failure(result.Conflict ? "Participants have already entered this category, so it cannot be removed." : result.Error!);
        return RedirectToAction(nameof(Index), new { eventId });
    }

    private async Task<CategoriesViewModel> BuildAsync(int? eventId, CategoryForm newForm, int? editId, CategoryForm? editForm)
    {
        var events = await MyEventsAsync();
        var selected = Own(events, eventId);
        var categories = selected is null ? [] : Take(await Api.ListCategoriesAsync(selected.EventId), []);
        if (editId is not null && editForm is null)
        {
            var current = categories.FirstOrDefault(c => c.CategoryId == editId);
            if (current is not null)
                editForm = new CategoryForm { Name = current.Name, MinAge = current.MinAge, MaxAge = current.MaxAge, DistanceKm = current.DistanceKm };
            else editId = null;
        }
        return new CategoriesViewModel
        {
            Picker = Picker("Categories", "Categories", "Choose an event to manage its age and distance categories.", selected?.EventId, events),
            Event = selected, Categories = categories, NewCategory = newForm, Editing = editForm ?? new CategoryForm(), EditingId = editId
        };
    }

    private static bool AgesOrdered(CategoryForm f) => !(f.MinAge > f.MaxAge);
    private static CategoryPayload ToPayload(CategoryForm f) => new(f.Name.Trim(), f.MinAge, f.MaxAge, f.DistanceKm);
}
