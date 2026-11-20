using System.Net;

namespace RaceDay.Web.Tests;

/// <summary>Session-based authentication and role-based navigation in the MVC application.</summary>
public class NavigationTests
{
    [Theory]
    [InlineData("/Organiser"), InlineData("/Organiser/Events"), InlineData("/Organiser/Categories"), InlineData("/Organiser/Enrolments"), InlineData("/Organiser/Results")]
    [InlineData("/Participant"), InlineData("/Participant/Enrolments"), InlineData("/Participant/Results"), InlineData("/Account/Profile")]
    public async Task Jarred_is_sent_to_login_when_opening_a_protected_page_without_a_session(string page)
    {
        using var factory = new WebFactory(); using var jarred = await factory.VisitAsync();

        var response = await jarred.GetAsync(page);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/Login?returnUrl=" + Uri.EscapeDataString(page), response.Headers.Location!.OriginalString);
        Assert.Empty(factory.Api.Calls);
    }

    [Theory]
    [InlineData("Organiser", "/Organiser")]
    [InlineData("Participant", "/Participant")]
    public async Task Jarred_lands_on_his_own_role_home_page_after_login(string role, string home)
    {
        using var factory = new WebFactory(); using var jarred = await factory.VisitAsync();
        factory.Api.On(HttpMethod.Post, "api/auth/login", HttpStatusCode.OK, WebFactory.Jarred(role));

        var response = await jarred.PostAsync("/Account/Login", ("Email", "jarred@raceday.co.za"), ("Password", "JarredPass123!"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(home, response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Jarred_returns_to_the_page_he_asked_for_after_logging_in()
    {
        using var factory = new WebFactory(); using var jarred = await factory.VisitAsync();
        factory.Api.On(HttpMethod.Post, "api/auth/login", HttpStatusCode.OK, WebFactory.Jarred("Participant"));

        var response = await jarred.PostAsync("/Account/Login", ("Email", "jarred@raceday.co.za"), ("Password", "JarredPass123!"), ("ReturnUrl", "/Participant/Results"));

        Assert.Equal("/Participant/Results", response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Jarred_as_a_participant_is_turned_away_from_every_organiser_page()
    {
        using var factory = new WebFactory(); using var jarred = await factory.LoginAsAsync("Participant");

        foreach (var page in new[] { "/Organiser", "/Organiser/Events", "/Organiser/Events/Create", "/Organiser/Results" })
        {
            var response = await jarred.GetAsync(page);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal("/Participant", response.Headers.Location!.OriginalString);
        }
        Assert.DoesNotContain(factory.Api.Calls, c => c.Path == "api/events/mine");
    }

    [Fact]
    public async Task Jarred_as_an_organiser_is_turned_away_from_every_participant_page()
    {
        using var factory = new WebFactory(); using var jarred = await factory.LoginAsAsync("Organiser");

        foreach (var page in new[] { "/Participant", "/Participant/Enrolments", "/Participant/Results", "/Participant/Events/Details/1" })
        {
            var response = await jarred.GetAsync(page);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal("/Organiser", response.Headers.Location!.OriginalString);
        }
    }

    [Fact]
    public async Task Jarred_sees_a_distinct_menu_for_each_role()
    {
        using var factory = new WebFactory();
        using var organiser = await factory.LoginAsAsync("Organiser");
        var organiserMenu = await (await organiser.GetAsync("/Organiser")).Content.ReadAsStringAsync();

        using var participant = await factory.LoginAsAsync("Participant");
        var participantMenu = await (await participant.GetAsync("/Participant")).Content.ReadAsStringAsync();

        foreach (var link in new[] { "/Organiser/Events", "/Organiser/Categories", "/Organiser/Enrolments", "/Organiser/Results" })
        {
            Assert.Contains($"href=\"{link}\"", organiserMenu);
            Assert.DoesNotContain($"href=\"{link}\"", participantMenu);
        }
        foreach (var link in new[] { "/Participant/Enrolments", "/Participant/Results" })
        {
            Assert.Contains($"href=\"{link}\"", participantMenu);
            Assert.DoesNotContain($"href=\"{link}\"", organiserMenu);
        }
    }

    [Fact]
    public async Task Jarred_gets_a_friendly_message_for_a_wrong_password_and_no_session()
    {
        using var factory = new WebFactory(); using var jarred = await factory.VisitAsync();
        factory.Api.On(HttpMethod.Post, "api/auth/login", HttpStatusCode.Unauthorized);

        var response = await jarred.PostAsync("/Account/Login", ("Email", "jarred@raceday.co.za"), ("Password", "wrong-password"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Incorrect email or password.", await response.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Redirect, (await jarred.GetAsync("/Participant")).StatusCode);
    }

    [Fact]
    public async Task Jarred_cannot_register_with_mismatched_passwords_and_the_api_is_not_called()
    {
        using var factory = new WebFactory(); using var jarred = await factory.VisitAsync();

        var response = await jarred.PostAsync("/Account/Register", ("FirstName", "Jarred"), ("LastName", "Tester"), ("Email", "jarred@raceday.co.za"),
            ("Role", "Participant"), ("Password", "JarredPass123!"), ("ConfirmPassword", "Different123!"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("The passwords do not match.", await response.Content.ReadAsStringAsync());
        Assert.DoesNotContain(factory.Api.Calls, c => c.Path == "api/auth/register");
    }

    [Fact]
    public async Task Jarred_registers_with_a_role_and_is_sent_to_login()
    {
        using var factory = new WebFactory(); using var jarred = await factory.VisitAsync();
        factory.Api.On(HttpMethod.Post, "api/auth/register", HttpStatusCode.Created, WebFactory.Jarred("Organiser"));

        var response = await jarred.PostAsync("/Account/Register", ("FirstName", "Jarred"), ("LastName", "Tester"), ("Email", "jarred@raceday.co.za"),
            ("Role", "Organiser"), ("Password", "JarredPass123!"), ("ConfirmPassword", "JarredPass123!"));

        Assert.Equal("/Account/Login", response.Headers.Location!.OriginalString);
        var sent = Assert.Single(factory.Api.Calls, c => c.Path == "api/auth/register");
        Assert.Contains("\"role\":\"Organiser\"", sent.Body);
    }
}
