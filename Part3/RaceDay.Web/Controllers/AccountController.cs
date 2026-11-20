using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Infrastructure;
using RaceDay.Web.Models.Api;
using RaceDay.Web.Models.Forms;
using RaceDay.Web.Models.ViewModels;
using RaceDay.Web.Services;

namespace RaceDay.Web.Controllers;

public class AccountController(RaceDayApiClient api) : RaceDayController(api)
{
    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        await HttpContext.Session.LoadAsync();
        if (CurrentUser is not null) return GoHome();
        return View(new LoginForm { ReturnUrl = returnUrl });
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (!ModelState.IsValid) return View(form);

        await HttpContext.Session.LoadAsync();
        HttpContext.Session.Clear(); // a new login always starts from a clean session
        var result = await Api.LoginAsync(form.Email, form.Password);
        if (!result.Ok)
        {
            ModelState.AddModelError("", result.Error!);
            form.Password = "";
            return View(form);
        }

        var user = result.Value;
        var sessionUser = new SessionUser(user.UserId, user.FirstName, user.LastName, user.Email, user.Role, user.ProfilePictureUrl);
        HttpContext.Session.SetUser(sessionUser);
        Success($"Welcome back, {user.FirstName}.");
        return Redirect(SafeReturnUrl(form.ReturnUrl, sessionUser));
    }

    [HttpGet]
    public async Task<IActionResult> Register()
    {
        await HttpContext.Session.LoadAsync();
        if (CurrentUser is not null) return GoHome();
        return View(new RegisterForm());
    }

    [HttpPost]
    public async Task<IActionResult> Register(RegisterForm form)
    {
        if (!ModelState.IsValid) return View(form);

        var result = await Api.RegisterAsync(new RegisterPayload(form.FirstName, form.LastName, form.Email, form.Password, form.Role, form.PhoneNumber));
        if (!result.Ok)
        {
            ModelState.AddModelError(result.Conflict ? nameof(form.Email) : "", result.Error!);
            return View(form);
        }
        Success("Your account has been created. Log in to get started.");
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.Session.LoadAsync();
        if (CurrentUser is not null) await Api.LogoutAsync(); // ends the API session; a failure must not trap the user signed in here
        HttpContext.Session.Clear();
        TempData["Info"] = "You have been logged out.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet, RequireRole]
    public async Task<IActionResult> Profile()
    {
        var me = await Api.GetMeAsync();
        var user = Take(me, ToDto(CurrentUser!));
        return View(new ProfileViewModel { User = user, Form = new ProfileForm { FirstName = user.FirstName, LastName = user.LastName, PhoneNumber = user.PhoneNumber } });
    }

    [HttpPost, RequireRole]
    public async Task<IActionResult> Profile(ProfileForm form)
    {
        if (!ModelState.IsValid) return View(new ProfileViewModel { User = ToDto(CurrentUser!), Form = form });

        var result = await Api.UpdateMeAsync(new ProfilePayload(form.FirstName, form.LastName, string.IsNullOrWhiteSpace(form.PhoneNumber) ? null : form.PhoneNumber));
        if (!result.Ok)
        {
            ModelState.AddModelError("", result.Error!);
            return View(new ProfileViewModel { User = ToDto(CurrentUser!), Form = form });
        }
        RefreshSession(result.Value);
        Success("Your profile has been updated.");
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost, RequireRole]
    public async Task<IActionResult> Picture(IFormFile? file)
    {
        var problem = ImageRules.Check(file);
        if (problem is not null) { Failure(problem); return RedirectToAction(nameof(Profile)); }

        var result = await Api.UploadPictureAsync(file!);
        if (!result.Ok) { Failure(result.Error!); return RedirectToAction(nameof(Profile)); }
        RefreshSession(result.Value);
        Success("Your profile picture has been updated.");
        return RedirectToAction(nameof(Profile));
    }

    private void RefreshSession(UserDto user) =>
        HttpContext.Session.SetUser(new SessionUser(user.UserId, user.FirstName, user.LastName, user.Email, user.Role, user.ProfilePictureUrl));

    private static UserDto ToDto(SessionUser u) => new(u.UserId, u.FirstName, u.LastName, u.Email, u.Role, null, u.ProfilePictureUrl);

    // Only follow return URLs that stay on this site and belong to the signed-in user's own area.
    private string SafeReturnUrl(string? returnUrl, SessionUser user)
    {
        var home = Display.HomeUrl(user);
        if (string.IsNullOrEmpty(returnUrl) || !Url.IsLocalUrl(returnUrl)) return home;
        var otherArea = user.IsOrganiser ? "/Participant" : "/Organiser";
        return returnUrl.StartsWith(otherArea, StringComparison.OrdinalIgnoreCase) ? home : returnUrl;
    }
}
