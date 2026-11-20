using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Services;

namespace RaceDay.Web.Areas.Participant.Controllers;

public class ResultsController(RaceDayApiClient api) : ParticipantController(api)
{
    public async Task<IActionResult> Index() => View(Take(await Api.MyResultsAsync(), []));
}
