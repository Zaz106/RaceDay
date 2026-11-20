using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Services;

namespace RaceDay.Web.Areas.Participant.Controllers;

public class EnrolmentsController(RaceDayApiClient api) : ParticipantController(api)
{
    public async Task<IActionResult> Index() => View(Take(await Api.MyEnrolmentsAsync(), []));

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await Api.CancelEnrolmentAsync(id);
        if (result.Ok) Success("Your entry has been cancelled. Cancelled entries stay in your history.");
        else Failure(result.Conflict ? "This entry already has a recorded result, so it cannot be cancelled." : result.Error!);
        return RedirectToAction(nameof(Index));
    }
}
