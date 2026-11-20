using System.Text.Json;

namespace RaceDay.Web.Services;

/// <summary>What the MVC session remembers about the signed-in user: ID and role drive navigation and page access.</summary>
public record SessionUser(int UserId, string FirstName, string LastName, string Email, string Role, string? ProfilePictureUrl)
{
    public const string Organiser = "Organiser";
    public const string Participant = "Participant";
    public string FullName => $"{FirstName} {LastName}".Trim();
    public string Initials => $"{FirstName.FirstOrDefault()}{LastName.FirstOrDefault()}".ToUpperInvariant();
    public bool IsOrganiser => Role == Organiser;
}

public static class SessionKeys
{
    public const string User = "raceday.user";
    public const string ApiCookie = "raceday.api-cookie";
}

public static class SessionExtensions
{
    public static SessionUser? GetUser(this ISession session)
    {
        var json = session.GetString(SessionKeys.User);
        if (json is null) return null;
        try { return JsonSerializer.Deserialize<SessionUser>(json); }
        catch (JsonException) { return null; }
    }

    public static void SetUser(this ISession session, SessionUser user) =>
        session.SetString(SessionKeys.User, JsonSerializer.Serialize(user));
}
