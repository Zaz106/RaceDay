using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using RaceDay.Web.Services;

namespace RaceDay.Web.Infrastructure;

/// <summary>
/// Protects a controller by session. No session sends the visitor to Login (remembering the page they wanted);
/// the wrong role is sent to their own home page. Leave <paramref name="role"/> empty to allow any signed-in user.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class RequireRoleAttribute(string? role = null) : Attribute, IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        await http.Session.LoadAsync(http.RequestAborted);
        var user = http.Session.GetUser();
        var tempData = http.RequestServices.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(http);

        if (user is null)
        {
            tempData["Warning"] = "Please log in to continue.";
            var returnUrl = http.Request.Method == "GET" ? http.Request.Path + http.Request.QueryString : null;
            context.Result = new RedirectToActionResult("Login", "Account", new { area = "", returnUrl });
            return;
        }
        if (role is not null && user.Role != role)
        {
            tempData["Error"] = $"That page is only available to {role}s.";
            context.Result = new RedirectResult(Display.HomeUrl(user));
        }
    }
}
