using System.Net;
using System.Net.Http.Json;
using RaceDay.Api.Contracts;
namespace RaceDay.Tests;
public class ResultTests
{
    [Fact]
    public async Task Jarred_records_results_only_after_event_and_sees_personal_history()
    {
        using var factory = new ApiFactory(); using var owner = await factory.LoginAs("Organiser");
        using var otherOwner = await factory.LoginAs("Organiser"); using var participant = await factory.LoginAs("Participant");
        using var otherParticipant = await factory.LoginAs("Participant"); using var publicClient = factory.Browser();
        var (id, category) = await ApiFactory.CreateEvent(owner);
        var entry = (await (await participant.PostAsJsonAsync($"/api/events/{id}/enrolments", new EnrolmentRequest(category))).Content.ReadFromJsonAsync<EnrolmentResponse>())!;
        var path = $"/api/enrolments/{entry.EnrolmentId}/results";
        var request = new ResultRequest(TimeSpan.FromMinutes(45), 5, 100);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync(path, request)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await otherOwner.PostAsJsonAsync(path, request)).StatusCode);
        await owner.PutAsJsonAsync($"/api/events/{id}", ApiFactory.Event(DateTime.UtcNow.AddDays(-1)));
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync(path, request with { FinishPosition = 101 })).StatusCode);
        var created = await owner.PostAsJsonAsync(path, request);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var result = (await created.Content.ReadFromJsonAsync<ResultResponse>())!;
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsJsonAsync(path, request)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await otherOwner.PutAsJsonAsync($"/api/results/{result.ResultId}", request)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsJsonAsync($"/api/results/{result.ResultId}", request with { FinishPosition = 4 })).StatusCode);
        var history = (await participant.GetFromJsonAsync<List<ResultResponse>>("/api/results/me"))!.Single();
        Assert.Equal(4, history.FinishPosition); Assert.Equal("Open", history.CategoryName); Assert.Equal(100, history.TotalFinishers);
        Assert.Empty((await otherParticipant.GetFromJsonAsync<List<ResultResponse>>("/api/results/me"))!);
        Assert.Single((await publicClient.GetFromJsonAsync<List<ResultResponse>>($"/api/events/{id}/results"))!);
        Assert.Equal(HttpStatusCode.Conflict, (await participant.DeleteAsync($"/api/enrolments/{entry.EnrolmentId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PutAsJsonAsync($"/api/events/{id}", ApiFactory.Event())).StatusCode);
    }
    [Fact]
    public async Task Jarred_cannot_record_result_for_cancelled_entry()
    {
        using var factory = new ApiFactory(); using var owner = await factory.LoginAs("Organiser"); using var participant = await factory.LoginAs("Participant");
        var (id, category) = await ApiFactory.CreateEvent(owner);
        var entry = (await (await participant.PostAsJsonAsync($"/api/events/{id}/enrolments", new EnrolmentRequest(category))).Content.ReadFromJsonAsync<EnrolmentResponse>())!;
        await participant.DeleteAsync($"/api/enrolments/{entry.EnrolmentId}");
        await owner.PutAsJsonAsync($"/api/events/{id}", ApiFactory.Event(DateTime.UtcNow.AddDays(-1)));
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync($"/api/enrolments/{entry.EnrolmentId}/results", new ResultRequest(TimeSpan.FromMinutes(45), 1, 10))).StatusCode);
    }
}
