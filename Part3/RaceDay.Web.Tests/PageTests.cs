using System.Net;
using System.Net.Http.Headers;
using RaceDay.Web.Models.Api;

namespace RaceDay.Web.Tests;

/// <summary>Organiser and Participant pages send the right data to the API and show what it returns.</summary>
public class PageTests
{
    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1];

    [Fact]
    public async Task Jarred_enrols_by_choosing_a_category_and_lands_on_my_events()
    {
        using var factory = new WebFactory(); using var jarred = await factory.LoginAsAsync("Participant");
        factory.Api.On(HttpMethod.Post, "api/events/5/enrolments", HttpStatusCode.Created,
            new EnrolmentDto(11, 7, "Jarred Tester", 5, "Jarred Memorial 10K", DateTime.UtcNow.AddDays(10), 3, "Open", EnrolmentStatus.Confirmed, DateTime.UtcNow));

        var response = await jarred.PostAsync("/Participant/Events/Enrol/5", ("categoryId", "3"));

        Assert.Equal("/Participant/Enrolments", response.Headers.Location!.OriginalString);
        var sent = Assert.Single(factory.Api.Calls, c => c.Path == "api/events/5/enrolments");
        Assert.Equal("{\"categoryId\":3}", sent.Body);
    }

    [Fact]
    public async Task Jarred_cannot_enrol_without_choosing_a_category()
    {
        using var factory = new WebFactory(); using var jarred = await factory.LoginAsAsync("Participant");

        var response = await jarred.PostAsync("/Participant/Events/Enrol/5", ("categoryId", "0"));

        Assert.Equal("/Participant/Events/Details/5", response.Headers.Location!.OriginalString);
        Assert.DoesNotContain(factory.Api.Calls, c => c.Path == "api/events/5/enrolments");
    }

    [Fact]
    public async Task Jarred_sees_his_finish_time_and_position_out_of_all_finishers()
    {
        using var factory = new WebFactory(); using var jarred = await factory.LoginAsAsync("Participant");
        factory.Api.On(HttpMethod.Get, "api/results/me", HttpStatusCode.OK, new[]
        {
            new ResultDto(1, 11, 5, "Jarred Memorial 10K", new DateTime(2026, 3, 14, 5, 0, 0, DateTimeKind.Utc), "Open", "Jarred Tester", new TimeSpan(1, 45, 30), 47, 312)
        });

        var html = await (await jarred.GetAsync("/Participant/Results")).Content.ReadAsStringAsync();

        Assert.Contains("Jarred Memorial 10K", html);
        Assert.Contains("Sat 14 Mar 2026", html);
        Assert.Contains("1:45:30", html);
        Assert.Contains("47th", html);
        Assert.Contains("of 312 finishers", html);
    }

    [Fact]
    public async Task Jarred_sees_colour_coded_statuses_on_my_events()
    {
        using var factory = new WebFactory(); using var jarred = await factory.LoginAsAsync("Participant");
        var soon = DateTime.UtcNow.AddDays(10);
        factory.Api.On(HttpMethod.Get, "api/enrolments/me", HttpStatusCode.OK, new[]
        {
            new EnrolmentDto(1, 7, "Jarred Tester", 1, "Confirmed Run", soon, 1, "Open", EnrolmentStatus.Confirmed, DateTime.UtcNow),
            new EnrolmentDto(2, 7, "Jarred Tester", 2, "Pending Walk", soon, 2, "Open", EnrolmentStatus.Pending, DateTime.UtcNow),
            new EnrolmentDto(3, 7, "Jarred Tester", 3, "Cancelled Ride", soon, 3, "Open", EnrolmentStatus.Cancelled, DateTime.UtcNow)
        });

        var html = await (await jarred.GetAsync("/Participant/Enrolments")).Content.ReadAsStringAsync();

        Assert.Contains("status status-confirmed", html);
        Assert.Contains("status status-pending", html);
        Assert.Contains("status status-cancelled", html);
        Assert.Equal(2, html.Split("Cancel entry").Length - 1);
    }

    [Fact]
    public async Task Jarred_creates_an_event_and_the_banner_goes_to_the_api_not_to_azure()
    {
        using var factory = new WebFactory(); using var jarred = await factory.LoginAsAsync("Organiser");
        factory.Api.On(HttpMethod.Post, "api/events", HttpStatusCode.Created, Pages.Event(9));
        factory.Api.On(HttpMethod.Post, "api/events/9/banner", HttpStatusCode.OK, Pages.Event(9) with { BannerImageUrl = "https://example.blob.core.windows.net/raceday-images/banners/a.jpg" });

        var response = await jarred.Client.PostAsync("/Organiser/Events/Create", EventForm(jarred.Token, "banner.jpg"));

        Assert.Equal("/Organiser/Events", response.Headers.Location!.OriginalString);
        var created = Assert.Single(factory.Api.Calls, c => c.Path == "api/events");
        Assert.Contains("\"eventDate\":\"2027-03-14T05:00:00Z\"", created.Body);
        Assert.Contains("\"eventTypeId\":1", created.Body);
        var upload = Assert.Single(factory.Api.Calls, c => c.Path == "api/events/9/banner");
        Assert.Contains("filename=banner.jpg", upload.Body);
        Assert.All(factory.Api.Calls, c => Assert.Equal("localhost:5248", c.Host));
    }

    [Fact]
    public async Task Jarred_cannot_upload_a_banner_that_is_not_an_image()
    {
        using var factory = new WebFactory(); using var jarred = await factory.LoginAsAsync("Organiser");

        var response = await jarred.Client.PostAsync("/Organiser/Events/Create", EventForm(jarred.Token, "notes.txt"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Choose a JPG, PNG or WEBP image.", await response.Content.ReadAsStringAsync());
        Assert.DoesNotContain(factory.Api.Calls, c => c.Path.StartsWith("api/events", StringComparison.Ordinal) && c.Method == HttpMethod.Post);
    }

    [Fact]
    public async Task Jarred_cannot_open_categories_for_an_event_he_does_not_own()
    {
        using var factory = new WebFactory(); using var jarred = await factory.LoginAsAsync("Organiser");
        factory.Api.On(HttpMethod.Get, "api/events/mine", HttpStatusCode.OK, new[]
        {
            new OrganiserEventDto(9, "Jarred Memorial 10K", DateTime.UtcNow.AddDays(10), "Durban", 10m, "Run", null, 0, 0, 0, 0)
        });

        var html = await (await jarred.GetAsync("/Organiser/Categories?eventId=99")).Content.ReadAsStringAsync();

        Assert.Contains("That event could not be found among your events.", html);
        Assert.DoesNotContain(factory.Api.Calls, c => c.Path == "api/events/99/categories");
    }

    [Fact]
    public async Task Jarred_cannot_publish_a_position_higher_than_the_number_of_finishers()
    {
        using var factory = new WebFactory(); using var jarred = await factory.LoginAsAsync("Organiser");

        var response = await jarred.PostAsync("/Organiser/Results/Save", ("EventId", "9"), ("EnrolmentId", "11"),
            ("FinishTime", "1:45:30"), ("FinishPosition", "313"), ("TotalFinishers", "312"));

        Assert.Equal("/Organiser/Results?eventId=9", response.Headers.Location!.OriginalString);
        Assert.DoesNotContain(factory.Api.Calls, c => c.Path.EndsWith("/results", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Jarred_publishes_a_result_with_finish_time_and_position()
    {
        using var factory = new WebFactory(); using var jarred = await factory.LoginAsAsync("Organiser");
        factory.Api.On(HttpMethod.Post, "api/enrolments/11/results", HttpStatusCode.Created,
            new ResultDto(1, 11, 9, "Jarred Memorial 10K", DateTime.UtcNow.AddDays(-1), "Open", "Jarred Tester", new TimeSpan(1, 45, 30), 47, 312));

        await jarred.PostAsync("/Organiser/Results/Save", ("EventId", "9"), ("EnrolmentId", "11"),
            ("FinishTime", "1:45:30"), ("FinishPosition", "47"), ("TotalFinishers", "312"));

        var sent = Assert.Single(factory.Api.Calls, c => c.Path == "api/enrolments/11/results");
        Assert.Equal("{\"finishTime\":\"01:45:30\",\"finishPosition\":47,\"totalFinishers\":312}", sent.Body);
    }

    private static MultipartFormDataContent EventForm(string token, string fileName)
    {
        var banner = new ByteArrayContent(Jpg);
        banner.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        return new MultipartFormDataContent
        {
            { new StringContent(token), "__RequestVerificationToken" },
            { new StringContent("Jarred Memorial 10K"), "Form.Name" },
            { new StringContent("A flat coastal run."), "Form.Description" },
            { new StringContent("2027-03-14T07:00"), "Form.EventDate" },
            { new StringContent("Durban"), "Form.Location" },
            { new StringContent("10"), "Form.DistanceKm" },
            { new StringContent("1"), "Form.EventTypeId" },
            { banner, "Form.Banner", fileName }
        };
    }
}

internal static class Pages
{
    public static EventDto Event(int id) =>
        new(id, 7, "Jarred Memorial 10K", "A flat coastal run.", DateTime.UtcNow.AddDays(30), "Durban", 10m, 1, "Run", null);
}
