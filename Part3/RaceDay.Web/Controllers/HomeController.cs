using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Infrastructure;
using RaceDay.Web.Models.ViewModels;
using RaceDay.Web.Services;

namespace RaceDay.Web.Controllers;

public class HomeController(RaceDayApiClient api) : RaceDayController(api)
{
    public async Task<IActionResult> Index()
    {
        await HttpContext.Session.LoadAsync();
        if (CurrentUser is not null) return GoHome();

        // Public preview of what is coming up; the events list is a public API endpoint.
        var events = Take(await Api.ListEventsAsync(null, null, null, upcoming: true), []);
        return View(new LandingViewModel { Upcoming = events.Take(3).ToList() });
    }

    [Route("Home/Error")]
    public IActionResult Error() => View();

    [Route("Home/Status/{code:int}")]
    public IActionResult Status(int code) => View(code);
}
