namespace RaceDay.Web.Services;

/// <summary>
/// Bridges the two sessions. The API identifies a user by its own HttpOnly session cookie; the browser never sees it.
/// This handler stores that cookie in the MVC session and replays it on every API call made for that user.
/// </summary>
public sealed class ApiSessionHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    public const string ApiCookieName = "RaceDay.Session";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var session = accessor.HttpContext?.Session;
        var cookie = session?.GetString(SessionKeys.ApiCookie);
        if (!string.IsNullOrEmpty(cookie)) request.Headers.TryAddWithoutValidation("Cookie", $"{ApiCookieName}={cookie}");

        var response = await base.SendAsync(request, ct);

        if (session is not null && response.Headers.TryGetValues("Set-Cookie", out var setCookies))
        {
            foreach (var header in setCookies)
            {
                if (!header.StartsWith(ApiCookieName + "=", StringComparison.Ordinal)) continue;
                var value = header[(ApiCookieName.Length + 1)..].Split(';', 2)[0];
                if (string.IsNullOrEmpty(value)) session.Remove(SessionKeys.ApiCookie);
                else session.SetString(SessionKeys.ApiCookie, value);
            }
        }
        return response;
    }
}
