using System.Net;

namespace RaceDay.Web.Tests;

/// <summary>How the MVC session and the API session work together, and what happens when the API misbehaves.</summary>
public class SessionTests
{
    [Fact]
    public async Task Jarred_api_session_cookie_is_forwarded_on_every_call_but_never_reaches_the_browser()
    {
        using var factory = new WebFactory(); using var jarred = await factory.VisitAsync();
        factory.Api.On(HttpMethod.Post, "api/auth/login", _ =>
        {
            var response = FakeApi.Reply(HttpStatusCode.OK, WebFactory.Jarred("Participant"));
            response.Headers.TryAddWithoutValidation("Set-Cookie", WebFactory.ApiCookie + "; path=/; httponly");
            return response;
        });

        var login = await jarred.PostAsync("/Account/Login", ("Email", "jarred@raceday.co.za"), ("Password", "JarredPass123!"));
        await jarred.GetAsync("/Participant/Results");
        await jarred.GetAsync("/Participant/Enrolments");

        var browserCookies = login.Headers.TryGetValues("Set-Cookie", out var values) ? values.ToList() : [];
        Assert.DoesNotContain(browserCookies, c => c.StartsWith("RaceDay.Session=", StringComparison.Ordinal));
        Assert.Equal(WebFactory.ApiCookie, Assert.Single(factory.Api.Calls, c => c.Path == "api/results/me").Cookie);
        Assert.Equal(WebFactory.ApiCookie, Assert.Single(factory.Api.Calls, c => c.Path == "api/enrolments/me").Cookie);
    }

    [Fact]
    public async Task Jarred_logging_out_ends_the_api_session_and_protects_pages_again()
    {
        using var factory = new WebFactory(); using var jarred = await factory.LoginAsAsync("Participant");

        var logout = await jarred.PostAsync("/Account/Logout");

        Assert.Equal("/Account/Login", logout.Headers.Location!.OriginalString);
        Assert.Equal(WebFactory.ApiCookie, Assert.Single(factory.Api.Calls, c => c.Path == "api/auth/logout").Cookie);
        var after = await jarred.GetAsync("/Participant");
        Assert.Equal(HttpStatusCode.Redirect, after.StatusCode);
        Assert.StartsWith("/Account/Login", after.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Jarred_is_returned_to_login_when_the_api_session_has_expired()
    {
        using var factory = new WebFactory(); using var jarred = await factory.LoginAsAsync("Participant");
        factory.Api.On(HttpMethod.Get, "api/enrolments/me", HttpStatusCode.Unauthorized);

        var response = await jarred.GetAsync("/Participant/Enrolments");

        Assert.Equal("/Account/Login", response.Headers.Location!.OriginalString);
        Assert.StartsWith("/Account/Login", (await jarred.GetAsync("/Participant/Results")).Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Jarred_sees_a_friendly_message_and_no_stack_trace_when_the_api_is_offline()
    {
        using var factory = new WebFactory(); using var jarred = await factory.LoginAsAsync("Participant");
        factory.Api.Offline = true;

        var response = await jarred.GetAsync("/Participant/Results");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("RaceDay is having trouble reaching its service right now.", html);
        Assert.DoesNotContain("Exception", html);
    }

    [Fact]
    public async Task Jarred_sees_the_api_validation_message_instead_of_raw_json()
    {
        using var factory = new WebFactory(); using var jarred = await factory.LoginAsAsync("Participant");
        factory.Api.On(HttpMethod.Get, "api/events/5", HttpStatusCode.OK, Pages.Event(5));
        factory.Api.On(HttpMethod.Post, "api/events/5/enrolments", HttpStatusCode.BadRequest,
            new { title = "Bad Request", status = 400, detail = "Enrolment closes when the event starts." });

        await jarred.PostAsync("/Participant/Events/Enrol/5", ("categoryId", "3"));
        var html = await (await jarred.GetAsync("/Participant/Events/Details/5")).Content.ReadAsStringAsync();

        Assert.Contains("Enrolment closes when the event starts.", html);
        Assert.DoesNotContain("\"status\":400", html);
    }
}
