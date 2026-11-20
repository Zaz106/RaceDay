using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Services;

namespace RaceDay.Web.Infrastructure;

/// <summary>Shared helpers for every controller: the signed-in user, flash messages and safe unwrapping of API results.</summary>
public abstract class RaceDayController(RaceDayApiClient api) : Controller
{
    protected RaceDayApiClient Api { get; } = api;
    protected SessionUser? CurrentUser => HttpContext.Session.GetUser();

    protected void Success(string message) => TempData["Success"] = message;
    protected void Failure(string message) => TempData["Error"] = message;

    /// <summary>Returns the API value, or <paramref name="fallback"/> after showing a friendly message on this page.</summary>
    protected T Take<T>(ApiResult<T> result, T fallback)
    {
        if (result.Ok) return result.Value;
        ViewData["Error"] ??= result.Error;
        return fallback;
    }

    protected IActionResult GoHome() => Redirect(Display.HomeUrl(CurrentUser));
}
