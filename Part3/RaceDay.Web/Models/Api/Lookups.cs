namespace RaceDay.Web.Models.Api;

/// <summary>Mirrors the API's EventTypes lookup table (seeded IDs 1 to 3).</summary>
public static class EventTypes
{
    public static readonly IReadOnlyList<(int Id, string Name)> All = [(1, "Run"), (2, "Walk"), (3, "Cycle")];

    public static bool IsValid(int id) => All.Any(t => t.Id == id);
}

/// <summary>Mirrors the API's Enrolments.Status check constraint.</summary>
public static class EnrolmentStatus
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Cancelled = "Cancelled";
}
