using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using RaceDay.Web.Services;

namespace RaceDay.Web.Infrastructure;

/// <summary>If the API reports that the session ended (idle timeout or API restart), clear ours and return to Login.</summary>
public sealed class ApiSessionExpiredFilter(ITempDataDictionaryFactory tempDataFactory) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not ApiSessionExpiredException) return;
        var http = context.HttpContext;
        http.Session.Clear();
        tempDataFactory.GetTempData(http)["Warning"] = "Your session has ended. Please log in again.";
        context.Result = new RedirectToActionResult("Login", "Account", new { area = "" });
        context.ExceptionHandled = true;
    }
}
