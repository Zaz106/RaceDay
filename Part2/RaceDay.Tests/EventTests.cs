using System.Net;
using System.Net.Http.Json;
using RaceDay.Api.Contracts;
namespace RaceDay.Tests;
public class EventTests
{
    [Fact]
    public async Task Jarred_manages_events_and_categories_with_owner_checks_and_filters()
    {
        using var factory = new ApiFactory(); using var owner = await factory.LoginAs("Organiser");
        using var other = await factory.LoginAs("Organiser"); using var publicClient = factory.Browser();
        var (id, category) = await ApiFactory.CreateEvent(owner);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.PutAsJsonAsync($"/api/events/{id}", ApiFactory.Event())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.DeleteAsync($"/api/events/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.GetAsync($"/api/events/{id}/enrolments")).StatusCode);
        var request = new CategoryRequest("Senior", 20, 65, 10);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.PostAsJsonAsync($"/api/events/{id}/categories", request)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.PutAsJsonAsync($"/api/categories/{category}", request)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.DeleteAsync($"/api/categories/{category}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsJsonAsync($"/api/categories/{category}", request)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsJsonAsync($"/api/categories/{category}", request with { MinAge = 90 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsJsonAsync($"/api/categories/{category}", request with { MinAge = -1 })).StatusCode);
        var update = ApiFactory.Event() with { Name = "Jarred Updated" };
        Assert.Equal(HttpStatusCode.OK, (await owner.PutAsJsonAsync($"/api/events/{id}", update)).StatusCode);
        Assert.Equal("Jarred Updated", (await publicClient.GetFromJsonAsync<EventResponse>($"/api/events/{id}"))!.Name);
        Assert.Single((await publicClient.GetFromJsonAsync<List<EventResponse>>($"/api/events?date={update.EventDate:yyyy-MM-dd}&type=1&location=Durban"))!);
        Assert.Empty((await publicClient.GetFromJsonAsync<List<EventResponse>>("/api/events?type=3"))!);
        Assert.Single((await publicClient.GetFromJsonAsync<List<CategoryResponse>>($"/api/events/{id}/categories"))!);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/categories/{category}")).StatusCode);
        await owner.PostAsJsonAsync($"/api/events/{id}/categories", request);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/events/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await publicClient.GetAsync($"/api/events/{id}")).StatusCode);
    }
    [Theory]
    [InlineData("", 10, 1)]
    [InlineData("Invalid distance", -1, 1)]
    [InlineData("Invalid type", 10, 9)]
    public async Task Jarred_cannot_create_invalid_events(string name, decimal distance, int type)
    {
        using var factory = new ApiFactory(); using var owner = await factory.LoginAs("Organiser");
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync("/api/events", ApiFactory.Event() with { Name = name, DistanceKm = distance, EventTypeId = type })).StatusCode);
    }
    [Theory]
    [InlineData("/api/events/999")]
    [InlineData("/api/events/999/categories")]
    [InlineData("/api/events/999/results")]
    public async Task Jarred_gets_not_found_for_missing_public_resources(string path)
    {
        using var factory = new ApiFactory(); using var client = factory.Browser();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path)).StatusCode);
    }
}
