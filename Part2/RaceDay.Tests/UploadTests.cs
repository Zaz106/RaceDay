using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using RaceDay.Api.Contracts;

namespace RaceDay.Tests;

public class UploadTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 1, 2, 3, 4];
    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1, 1, 2, 3];

    private static MultipartFormDataContent Form(byte[] bytes, string fileName = "image.png", string field = "file")
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return new MultipartFormDataContent { { file, field, fileName } };
    }

    [Fact]
    public async Task Organiser_can_upload_a_banner_and_the_url_is_saved_on_the_event()
    {
        using var factory = new ApiFactory(); using var organiser = await factory.LoginAs("Organiser");
        var (eventId, _) = await ApiFactory.CreateEvent(organiser);

        var response = await organiser.PostAsync($"/api/events/{eventId}/banner", Form(Png));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var ev = await response.Content.ReadFromJsonAsync<EventResponse>();
        Assert.NotNull(ev?.BannerImageUrl);
        Assert.Contains("/banners/", ev.BannerImageUrl);
        Assert.EndsWith(".png", ev.BannerImageUrl);
        Assert.Single(factory.Storage.Stored);
        var fetched = await organiser.GetFromJsonAsync<EventResponse>($"/api/events/{eventId}");
        Assert.Equal(ev.BannerImageUrl, fetched!.BannerImageUrl);
    }

    [Fact]
    public async Task Replacing_a_banner_deletes_the_previous_image()
    {
        using var factory = new ApiFactory(); using var organiser = await factory.LoginAs("Organiser");
        var (eventId, _) = await ApiFactory.CreateEvent(organiser);
        var first = await (await organiser.PostAsync($"/api/events/{eventId}/banner", Form(Png))).Content.ReadFromJsonAsync<EventResponse>();

        var second = await (await organiser.PostAsync($"/api/events/{eventId}/banner", Form(Jpg, "photo.jpg"))).Content.ReadFromJsonAsync<EventResponse>();

        Assert.NotEqual(first!.BannerImageUrl, second!.BannerImageUrl);
        Assert.EndsWith(".jpg", second.BannerImageUrl);
        Assert.Contains(first.BannerImageUrl!, factory.Storage.Deleted);
    }

    [Fact]
    public async Task Deleting_an_event_removes_its_banner_blob()
    {
        using var factory = new ApiFactory(); using var organiser = await factory.LoginAs("Organiser");
        var (eventId, categoryId) = await ApiFactory.CreateEvent(organiser);
        var ev = await (await organiser.PostAsync($"/api/events/{eventId}/banner", Form(Png))).Content.ReadFromJsonAsync<EventResponse>();
        Assert.Equal(HttpStatusCode.NoContent, (await organiser.DeleteAsync($"/api/categories/{categoryId}")).StatusCode);

        var response = await organiser.DeleteAsync($"/api/events/{eventId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains(ev!.BannerImageUrl!, factory.Storage.Deleted);
    }

    [Fact]
    public async Task Another_organiser_cannot_upload_a_banner_for_someone_elses_event()
    {
        using var factory = new ApiFactory(); using var owner = await factory.LoginAs("Organiser"); using var other = await factory.LoginAs("Organiser");
        var (eventId, _) = await ApiFactory.CreateEvent(owner);

        var response = await other.PostAsync($"/api/events/{eventId}/banner", Form(Png));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(factory.Storage.Stored);
    }

    [Fact]
    public async Task Participants_and_anonymous_users_cannot_upload_banners()
    {
        using var factory = new ApiFactory(); using var owner = await factory.LoginAs("Organiser");
        using var participant = await factory.LoginAs("Participant"); using var anonymous = factory.Browser();
        var (eventId, _) = await ApiFactory.CreateEvent(owner);

        Assert.Equal(HttpStatusCode.Forbidden, (await participant.PostAsync($"/api/events/{eventId}/banner", Form(Png))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync($"/api/events/{eventId}/banner", Form(Png))).StatusCode);
        Assert.Empty(factory.Storage.Stored);
    }

    [Fact]
    public async Task Banner_for_a_missing_event_returns_404()
    {
        using var factory = new ApiFactory(); using var organiser = await factory.LoginAs("Organiser");
        Assert.Equal(HttpStatusCode.NotFound, (await organiser.PostAsync("/api/events/99999/banner", Form(Png))).StatusCode);
    }

    [Fact]
    public async Task Files_that_are_not_real_images_are_rejected_even_with_an_image_name()
    {
        using var factory = new ApiFactory(); using var organiser = await factory.LoginAs("Organiser");
        var (eventId, _) = await ApiFactory.CreateEvent(organiser);

        var response = await organiser.PostAsync($"/api/events/{eventId}/banner", Form("not an image"u8.ToArray(), "evil.png"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(factory.Storage.Stored);
    }

    [Fact]
    public async Task Images_larger_than_five_megabytes_are_rejected()
    {
        using var factory = new ApiFactory(); using var organiser = await factory.LoginAs("Organiser");
        var (eventId, _) = await ApiFactory.CreateEvent(organiser);
        var big = new byte[5 * 1024 * 1024 + 1];
        Png.CopyTo(big, 0);

        var response = await organiser.PostAsync($"/api/events/{eventId}/banner", Form(big));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(factory.Storage.Stored);
    }

    [Fact]
    public async Task A_request_without_a_file_is_a_400_not_a_crash()
    {
        using var factory = new ApiFactory(); using var organiser = await factory.LoginAs("Organiser");
        var (eventId, _) = await ApiFactory.CreateEvent(organiser);

        var response = await organiser.PostAsync($"/api/events/{eventId}/banner", Form(Png, field: "wrong"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Unconfigured_storage_returns_a_friendly_503()
    {
        using var factory = new ApiFactory(); using var organiser = await factory.LoginAs("Organiser");
        factory.Storage.IsConfigured = false;
        var (eventId, _) = await ApiFactory.CreateEvent(organiser);

        var response = await organiser.PostAsync($"/api/events/{eventId}/banner", Form(Png));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("not configured", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Any_logged_in_user_can_upload_a_profile_picture()
    {
        using var factory = new ApiFactory(); using var participant = await factory.LoginAs("Participant");

        var response = await participant.PostAsync("/api/users/me/picture", Form(Png));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserResponse>();
        Assert.Contains("/profiles/", user!.ProfilePictureUrl);
        var me = await participant.GetFromJsonAsync<UserResponse>("/api/users/me");
        Assert.Equal(user.ProfilePictureUrl, me!.ProfilePictureUrl);
    }

    [Fact]
    public async Task Profile_picture_requires_a_session()
    {
        using var factory = new ApiFactory(); using var anonymous = factory.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync("/api/users/me/picture", Form(Png))).StatusCode);
    }

    [Fact]
    public async Task Organiser_event_summary_counts_enrolments_and_is_isolated_per_organiser()
    {
        using var factory = new ApiFactory(); using var organiser = await factory.LoginAs("Organiser");
        using var other = await factory.LoginAs("Organiser"); using var participant = await factory.LoginAs("Participant");
        var (eventId, categoryId) = await ApiFactory.CreateEvent(organiser);
        (await participant.PostAsJsonAsync($"/api/events/{eventId}/enrolments", new EnrolmentRequest(categoryId))).EnsureSuccessStatusCode();

        var mine = await organiser.GetFromJsonAsync<List<OrganiserEventResponse>>("/api/events/mine");
        var theirs = await other.GetFromJsonAsync<List<OrganiserEventResponse>>("/api/events/mine");

        var summary = Assert.Single(mine!);
        Assert.Equal(eventId, summary.EventId);
        Assert.Equal(1, summary.EnrolmentCount);
        Assert.Equal(1, summary.CategoryCount);
        Assert.Equal(0, summary.ResultCount);
        Assert.Empty(theirs!);
        Assert.Equal(HttpStatusCode.Forbidden, (await participant.GetAsync("/api/events/mine")).StatusCode);
        using var anonymous = factory.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/events/mine")).StatusCode);
    }

    [Fact]
    public async Task Upcoming_filter_hides_events_that_have_already_started()
    {
        using var factory = new ApiFactory(); using var organiser = await factory.LoginAs("Organiser");
        (await organiser.PostAsJsonAsync("/api/events", ApiFactory.Event(DateTime.UtcNow.AddDays(-3)))).EnsureSuccessStatusCode();
        (await organiser.PostAsJsonAsync("/api/events", ApiFactory.Event(DateTime.UtcNow.AddDays(3)))).EnsureSuccessStatusCode();

        var all = await organiser.GetFromJsonAsync<List<EventResponse>>("/api/events");
        var upcoming = await organiser.GetFromJsonAsync<List<EventResponse>>("/api/events?upcoming=true");

        Assert.Equal(2, all!.Count);
        Assert.Single(upcoming!);
        Assert.True(upcoming![0].EventDate > DateTime.UtcNow);
    }
}
