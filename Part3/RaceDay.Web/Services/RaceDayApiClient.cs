using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using RaceDay.Web.Models.Api;

namespace RaceDay.Web.Services;

/// <summary>Every data operation in the MVC app goes through this typed client; there is no database or business logic here.</summary>
public sealed class RaceDayApiClient(HttpClient http, ILogger<RaceDayApiClient> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // ---- Authentication ----
    public Task<ApiResult<UserDto>> LoginAsync(string email, string password, CancellationToken ct = default) =>
        SendAsync<UserDto>(HttpMethod.Post, "api/auth/login", new { email, password }, ct, sessionCall: false);
    public Task<ApiResult<UserDto>> RegisterAsync(RegisterPayload payload, CancellationToken ct = default) =>
        SendAsync<UserDto>(HttpMethod.Post, "api/auth/register", payload, ct, sessionCall: false);
    public Task<ApiResult> LogoutAsync(CancellationToken ct = default) => SendAsync(HttpMethod.Post, "api/auth/logout", null, ct, sessionCall: false);

    // ---- Profile ----
    public Task<ApiResult<UserDto>> GetMeAsync(CancellationToken ct = default) => SendAsync<UserDto>(HttpMethod.Get, "api/users/me", null, ct);
    public Task<ApiResult<UserDto>> UpdateMeAsync(ProfilePayload payload, CancellationToken ct = default) =>
        SendAsync<UserDto>(HttpMethod.Put, "api/users/me", payload, ct);
    public Task<ApiResult<UserDto>> UploadPictureAsync(IFormFile file, CancellationToken ct = default) =>
        UploadAsync<UserDto>("api/users/me/picture", file, ct);

    // ---- Events ----
    public Task<ApiResult<List<EventDto>>> ListEventsAsync(DateOnly? date, int? type, string? location, bool upcoming, CancellationToken ct = default)
    {
        var query = new List<string>();
        if (upcoming) query.Add("upcoming=true");
        if (date is { } d) query.Add($"date={d:yyyy-MM-dd}");
        if (type is { } t) query.Add($"type={t}");
        if (!string.IsNullOrWhiteSpace(location)) query.Add($"location={Uri.EscapeDataString(location.Trim())}");
        return SendAsync<List<EventDto>>(HttpMethod.Get, "api/events" + (query.Count > 0 ? "?" + string.Join('&', query) : ""), null, ct);
    }
    public Task<ApiResult<EventDto>> GetEventAsync(int id, CancellationToken ct = default) => SendAsync<EventDto>(HttpMethod.Get, $"api/events/{id}", null, ct);
    public Task<ApiResult<List<OrganiserEventDto>>> MyEventsAsync(CancellationToken ct = default) =>
        SendAsync<List<OrganiserEventDto>>(HttpMethod.Get, "api/events/mine", null, ct);
    public Task<ApiResult<EventDto>> CreateEventAsync(EventPayload payload, CancellationToken ct = default) =>
        SendAsync<EventDto>(HttpMethod.Post, "api/events", payload, ct);
    public Task<ApiResult<EventDto>> UpdateEventAsync(int id, EventPayload payload, CancellationToken ct = default) =>
        SendAsync<EventDto>(HttpMethod.Put, $"api/events/{id}", payload, ct);
    public Task<ApiResult> DeleteEventAsync(int id, CancellationToken ct = default) => SendAsync(HttpMethod.Delete, $"api/events/{id}", null, ct);
    public Task<ApiResult<EventDto>> UploadBannerAsync(int id, IFormFile file, CancellationToken ct = default) =>
        UploadAsync<EventDto>($"api/events/{id}/banner", file, ct);

    // ---- Categories ----
    public Task<ApiResult<List<CategoryDto>>> ListCategoriesAsync(int eventId, CancellationToken ct = default) =>
        SendAsync<List<CategoryDto>>(HttpMethod.Get, $"api/events/{eventId}/categories", null, ct);
    public Task<ApiResult<CategoryDto>> CreateCategoryAsync(int eventId, CategoryPayload payload, CancellationToken ct = default) =>
        SendAsync<CategoryDto>(HttpMethod.Post, $"api/events/{eventId}/categories", payload, ct);
    public Task<ApiResult<CategoryDto>> UpdateCategoryAsync(int id, CategoryPayload payload, CancellationToken ct = default) =>
        SendAsync<CategoryDto>(HttpMethod.Put, $"api/categories/{id}", payload, ct);
    public Task<ApiResult> DeleteCategoryAsync(int id, CancellationToken ct = default) => SendAsync(HttpMethod.Delete, $"api/categories/{id}", null, ct);

    // ---- Enrolments ----
    public Task<ApiResult<EnrolmentDto>> EnrolAsync(int eventId, int categoryId, CancellationToken ct = default) =>
        SendAsync<EnrolmentDto>(HttpMethod.Post, $"api/events/{eventId}/enrolments", new { categoryId }, ct);
    public Task<ApiResult<List<EnrolmentDto>>> MyEnrolmentsAsync(CancellationToken ct = default) =>
        SendAsync<List<EnrolmentDto>>(HttpMethod.Get, "api/enrolments/me", null, ct);
    public Task<ApiResult<List<EnrolmentDto>>> EventEnrolmentsAsync(int eventId, CancellationToken ct = default) =>
        SendAsync<List<EnrolmentDto>>(HttpMethod.Get, $"api/events/{eventId}/enrolments", null, ct);
    public Task<ApiResult> CancelEnrolmentAsync(int id, CancellationToken ct = default) => SendAsync(HttpMethod.Delete, $"api/enrolments/{id}", null, ct);

    // ---- Results ----
    public Task<ApiResult<ResultDto>> CreateResultAsync(int enrolmentId, ResultPayload payload, CancellationToken ct = default) =>
        SendAsync<ResultDto>(HttpMethod.Post, $"api/enrolments/{enrolmentId}/results", payload, ct);
    public Task<ApiResult<ResultDto>> UpdateResultAsync(int id, ResultPayload payload, CancellationToken ct = default) =>
        SendAsync<ResultDto>(HttpMethod.Put, $"api/results/{id}", payload, ct);
    public Task<ApiResult<List<ResultDto>>> MyResultsAsync(CancellationToken ct = default) =>
        SendAsync<List<ResultDto>>(HttpMethod.Get, "api/results/me", null, ct);
    public Task<ApiResult<List<ResultDto>>> EventResultsAsync(int eventId, CancellationToken ct = default) =>
        SendAsync<List<ResultDto>>(HttpMethod.Get, $"api/events/{eventId}/results", null, ct);

    // ---- Plumbing ----
    private async Task<ApiResult<T>> UploadAsync<T>(string url, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        using var content = new MultipartFormDataContent();
        var part = new StreamContent(stream);
        if (MediaTypeHeaderValue.TryParse(file.ContentType, out var type)) part.Headers.ContentType = type;
        content.Add(part, "file", Path.GetFileName(file.FileName));
        return await SendAsync<T>(HttpMethod.Post, url, content, ct);
    }

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string url, object? body, CancellationToken ct, bool sessionCall = true)
    {
        var (response, failure) = await ExecuteAsync(method, url, body, ct, sessionCall);
        if (response is null) return ApiResult<T>.From(failure!);
        using (response)
        {
            if (!response.IsSuccessStatusCode) return ApiResult<T>.From(await FailureAsync(response, ct));
            try
            {
                var value = await response.Content.ReadFromJsonAsync<T>(Json, ct);
                return value is null ? ApiResult<T>.Failure(502, Messages.Unexpected) : ApiResult<T>.Success(value, (int)response.StatusCode);
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Unreadable API response from {Url}", url);
                return ApiResult<T>.Failure(502, Messages.Unexpected);
            }
        }
    }

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, object? body, CancellationToken ct, bool sessionCall = true)
    {
        var (response, failure) = await ExecuteAsync(method, url, body, ct, sessionCall);
        if (response is null) return failure!;
        using (response)
            return response.IsSuccessStatusCode ? ApiResult.Success((int)response.StatusCode) : await FailureAsync(response, ct);
    }

    private async Task<(HttpResponseMessage? Response, ApiResult? Failure)> ExecuteAsync(
        HttpMethod method, string url, object? body, CancellationToken ct, bool sessionCall)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is HttpContent multipart) request.Content = multipart;
        else if (body is not null) request.Content = JsonContent.Create(body, options: Json);
        try
        {
            var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized && sessionCall)
            {
                response.Dispose();
                throw new ApiSessionExpiredException();
            }
            return (response, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "RaceDay API unreachable ({Method} {Url})", method, url);
            return (null, ApiResult.Failure(0, Messages.Unavailable));
        }
    }

    private async Task<ApiResult> FailureAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var status = (int)response.StatusCode;
        string? detail = null;
        try
        {
            var text = await response.Content.ReadAsStringAsync(ct);
            if (text.TrimStart().StartsWith('{')) detail = ReadProblem(text);
        }
        catch (Exception ex) when (ex is JsonException or HttpRequestException or IOException)
        {
            logger.LogDebug(ex, "Could not read API error body");
        }
        if (detail is null || status >= 500 && status != 503)
            detail = status switch
            {
                400 => "Some of the details were not valid. Please check the form and try again.",
                401 => "Incorrect email or password.",
                403 => "You do not have permission to do that.",
                404 => "We could not find that. It may have been removed.",
                409 => "That change conflicts with existing information.",
                503 => "That feature is temporarily unavailable. Please try again later.",
                _ => Messages.Unexpected
            };
        return ApiResult.Failure(status, detail);
    }

    // Reads ProblemDetails: field validation messages first, then the detail text.
    private static string? ReadProblem(string text)
    {
        using var doc = JsonDocument.Parse(text);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object) return null;
        if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
        {
            var messages = errors.EnumerateObject().SelectMany(p => p.Value.ValueKind == JsonValueKind.Array
                    ? p.Value.EnumerateArray().ToList() : new List<JsonElement>())
                .Select(m => m.GetString()).Where(m => !string.IsNullOrWhiteSpace(m)).Distinct().ToList();
            if (messages.Count > 0) return string.Join(" ", messages);
        }
        return root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String ? detail.GetString() : null;
    }

    private static class Messages
    {
        public const string Unavailable = "RaceDay is having trouble reaching its service right now. Please try again in a moment.";
        public const string Unexpected = "Something went wrong on our side. Please try again.";
    }
}
