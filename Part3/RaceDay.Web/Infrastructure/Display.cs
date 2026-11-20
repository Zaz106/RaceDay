using System.Globalization;
using RaceDay.Web.Services;

namespace RaceDay.Web.Infrastructure;

/// <summary>Formatting helpers so every page shows dates, distances, positions and statuses the same way.</summary>
public static class Display
{
    // The API stores UTC. RaceDay events are South African, so everything is shown in SAST (UTC+2, no daylight saving).
    private static readonly TimeSpan Sast = TimeSpan.FromHours(2);
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static DateTime ToUtc(DateTime value) => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc);
    public static DateTime ToSast(DateTime utc) => ToUtc(utc) + Sast;
    public static DateTime FromSastToUtc(DateTime sast) => DateTime.SpecifyKind(sast - Sast, DateTimeKind.Utc);

    public static bool IsPast(DateTime utc) => ToUtc(utc) <= DateTime.UtcNow;

    public static string Date(DateTime utc) => ToSast(utc).ToString("ddd d MMM yyyy", Inv);
    public static string DateTimeText(DateTime utc) => ToSast(utc).ToString("ddd d MMM yyyy, HH:mm", Inv);
    public static string Day(DateTime utc) => ToSast(utc).ToString("dd", Inv);
    public static string Month(DateTime utc) => ToSast(utc).ToString("MMM", Inv).ToUpperInvariant();
    public static string InputValue(DateTime utc) => ToSast(utc).ToString("yyyy-MM-dd'T'HH:mm", Inv);
    public static string DateInput(DateOnly? date) => date?.ToString("yyyy-MM-dd", Inv) ?? "";

    public static string Distance(decimal km) => km.ToString("0.##", Inv) + " km";
    public static string Distance(decimal? km) => km.HasValue ? Distance(km.Value) : "";
    public static string FinishTime(TimeSpan time) => time.ToString(@"h\:mm\:ss", Inv);

    public static string Ordinal(int number)
    {
        var suffix = (number % 100) is 11 or 12 or 13 ? "th" : (number % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
        return number.ToString(Inv) + suffix;
    }

    public static string Position(int position, int total) => $"{Ordinal(position)} of {total.ToString(Inv)} finishers";

    public static string Countdown(DateTime utc)
    {
        var days = (int)Math.Ceiling((ToUtc(utc) - DateTime.UtcNow).TotalDays);
        return days switch { <= 0 => "Today", 1 => "Tomorrow", _ => $"In {days} days" };
    }

    public static string AgeRange(int? min, int? max) => (min, max) switch
    {
        (null, null) => "All ages",
        (int a, null) => $"{a}+ years",
        (null, int b) => $"Up to {b} years",
        (int a, int b) => $"{a} to {b} years"
    };

    public static string StatusClass(string? status) => (status ?? "").ToLowerInvariant() switch
    {
        "confirmed" => "status-confirmed",
        "pending" => "status-pending",
        "cancelled" => "status-cancelled",
        "upcoming" => "status-upcoming",
        _ => "status-finished"
    };

    public static string HomeUrl(SessionUser? user) => user?.Role switch
    {
        SessionUser.Organiser => "/Organiser",
        SessionUser.Participant => "/Participant",
        _ => "/"
    };
}
