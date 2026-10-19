using System.Net;
using System.Net.Http.Json;
using RaceDay.Api.Contracts;
namespace RaceDay.Tests;
public class EnrolmentTests
{
    [Fact]
    public async Task Jarred_enters_correct_category_and_preserves_cancelled_history()
    {
        using var factory = new ApiFactory(); using var owner = await factory.LoginAs("Organiser");
        using var participant = await factory.LoginAs("Participant"); using var other = await factory.LoginAs("Participant");
        var (id, category) = await ApiFactory.CreateEvent(owner);
        var (_, wrongCategory) = await ApiFactory.CreateEvent(owner);
        Assert.Equal(HttpStatusCode.NotFound, (await participant.PostAsJsonAsync($"/api/events/{id}/enrolments", new EnrolmentRequest(wrongCategory))).StatusCode);
        var response = await participant.PostAsJsonAsync($"/api/events/{id}/enrolments", new EnrolmentRequest(category));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var entry = (await response.Content.ReadFromJsonAsync<EnrolmentResponse>())!;
        Assert.Equal(category, entry.CategoryId); Assert.Equal(id, entry.EventId); Assert.Equal("Confirmed", entry.Status);
        Assert.Single((await participant.GetFromJsonAsync<List<EnrolmentResponse>>("/api/enrolments/me"))!);
        Assert.Empty((await other.GetFromJsonAsync<List<EnrolmentResponse>>("/api/enrolments/me"))!);
        Assert.Single((await owner.GetFromJsonAsync<List<EnrolmentResponse>>($"/api/events/{id}/enrolments"))!);
        Assert.Equal(HttpStatusCode.Conflict, (await participant.PostAsJsonAsync($"/api/events/{id}/enrolments", new EnrolmentRequest(category))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.DeleteAsync($"/api/enrolments/{entry.EnrolmentId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.DeleteAsync($"/api/events/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.DeleteAsync($"/api/categories/{category}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await participant.DeleteAsync($"/api/enrolments/{entry.EnrolmentId}")).StatusCode);
        Assert.Equal("Cancelled", (await participant.GetFromJsonAsync<List<EnrolmentResponse>>("/api/enrolments/me"))!.Single().Status);
        Assert.Equal(HttpStatusCode.Conflict, (await participant.PostAsJsonAsync($"/api/events/{id}/enrolments", new EnrolmentRequest(category))).StatusCode);
        await owner.PutAsJsonAsync($"/api/events/{id}", ApiFactory.Event(DateTime.UtcNow.AddDays(-1)));
        Assert.Equal(HttpStatusCode.BadRequest, (await other.PostAsJsonAsync($"/api/events/{id}/enrolments", new EnrolmentRequest(category))).StatusCode);
    }
}
