using System.Linq.Expressions;
using RaceDay.Api.Models;
namespace RaceDay.Api.Contracts;
public record UserResponse(int UserId, string FirstName, string LastName, string Email, string Role, string? PhoneNumber, string? ProfilePictureUrl)
{
    public static UserResponse From(User u) => new(u.UserId, u.FirstName, u.LastName, u.Email, u.Role, u.PhoneNumber, u.ProfilePictureUrl);
}
public record EventResponse(int EventId, int OrganiserId, string Name, string? Description, DateTime EventDate,
    string Location, decimal DistanceKm, int EventTypeId, string EventType, string? BannerImageUrl)
{
    public static readonly Expression<Func<RaceEvent, EventResponse>> Projection = e =>
        new(e.EventId, e.OrganiserId, e.Name, e.Description, e.EventDate, e.Location, e.DistanceKm, e.EventTypeId, e.EventType.Name, e.BannerImageUrl);
}
/// <summary>An event owned by the Organiser with live counts for the dashboard. EnrolmentCount excludes cancelled entries.</summary>
public record OrganiserEventResponse(int EventId, string Name, DateTime EventDate, string Location, decimal DistanceKm,
    string EventType, string? BannerImageUrl, int EnrolmentCount, int PendingCount, int CategoryCount, int ResultCount);
public record CategoryResponse(int CategoryId, int EventId, string Name, int? MinAge, int? MaxAge, decimal? DistanceKm)
{
    public static CategoryResponse From(Category c) => new(c.CategoryId, c.EventId, c.Name, c.MinAge, c.MaxAge, c.DistanceKm);
}
public record EnrolmentResponse(int EnrolmentId, int ParticipantId, string ParticipantName, int EventId,
    string EventName, DateTime EventDate, int CategoryId, string CategoryName, string Status, DateTime EnrolmentDate)
{
    public static readonly Expression<Func<Enrolment, EnrolmentResponse>> Projection = e =>
        new(e.EnrolmentId, e.ParticipantId, e.Participant.FirstName + " " + e.Participant.LastName,
            e.EventId, e.Event.Name, e.Event.EventDate, e.CategoryId, e.Category.Name, e.Status, e.EnrolmentDate);
}
public record ResultResponse(int ResultId, int EnrolmentId, int EventId, string EventName, DateTime EventDate,
    string CategoryName, string ParticipantName, TimeSpan FinishTime, int FinishPosition, int TotalFinishers)
{
    public static readonly Expression<Func<RaceResult, ResultResponse>> Projection = r =>
        new(r.ResultId, r.EnrolmentId, r.Enrolment.EventId, r.Enrolment.Event.Name, r.Enrolment.Event.EventDate,
            r.Enrolment.Category.Name, r.Enrolment.Participant.FirstName + " " + r.Enrolment.Participant.LastName,
            r.FinishTime, r.FinishPosition, r.TotalFinishers);
}
