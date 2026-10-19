using System.Net;
using System.Net.Http.Json;
namespace RaceDay.Tests;
public class AccessTests
{
    public static TheoryData<string, string, string> ProtectedRoutes => new()
    {
        {"GET", "/api/users/me", "Any"}, {"PUT", "/api/users/me", "Any"}, {"POST", "/api/auth/logout", "Any"},
        {"POST", "/api/events", "Organiser"}, {"PUT", "/api/events/1", "Organiser"}, {"DELETE", "/api/events/1", "Organiser"},
        {"POST", "/api/events/1/categories", "Organiser"}, {"PUT", "/api/categories/1", "Organiser"}, {"DELETE", "/api/categories/1", "Organiser"},
        {"POST", "/api/events/1/enrolments", "Participant"}, {"GET", "/api/enrolments/me", "Participant"},
        {"GET", "/api/events/1/enrolments", "Organiser"}, {"DELETE", "/api/enrolments/1", "Participant"},
        {"POST", "/api/enrolments/1/results", "Organiser"}, {"PUT", "/api/results/1", "Organiser"}, {"GET", "/api/results/me", "Participant"}
    };
    [Theory, MemberData(nameof(ProtectedRoutes))]
    public async Task Jarred_checks_every_protected_route_rejects_anonymous_and_wrong_role(string method, string path, string role)
    {
        using var factory = new ApiFactory(); using var anonymous = factory.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.SendAsync(new(new HttpMethod(method), path) { Content = JsonContent.Create(new { }) })).StatusCode);
        if (role == "Any") return;
        using var wrongRole = await factory.LoginAs(role == "Organiser" ? "Participant" : "Organiser");
        Assert.Equal(HttpStatusCode.Forbidden, (await wrongRole.SendAsync(new(new HttpMethod(method), path) { Content = JsonContent.Create(new { }) })).StatusCode);
    }
}
