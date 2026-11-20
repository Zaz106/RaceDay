using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Models.ViewModels;
using RaceDay.Web.Services;

namespace RaceDay.Web.Areas.Organiser.Controllers;

public class HomeController(RaceDayApiClient api) : OrganiserController(api)
{
    public async Task<IActionResult> Index() => View(new DashboardViewModel { Events = await MyEventsAsync() });
}
