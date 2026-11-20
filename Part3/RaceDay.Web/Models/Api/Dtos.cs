namespace RaceDay.Web.Models.Api;

// Read-only copies of the JSON the API returns. They contain no business logic.
public record UserDto(int UserId, string FirstName, string LastName, string Email, string Role, string? PhoneNumber, string? ProfilePictureUrl);

public record EventDto(int EventId, int OrganiserId, string Name, string? Description, DateTime EventDate,
    string Location, decimal DistanceKm, int EventTypeId, string EventType, string? BannerImageUrl);

public record OrganiserEventDto(int EventId, string Name, DateTime EventDate, string Location, decimal DistanceKm,
    string EventType, string? BannerImageUrl, int EnrolmentCount, int PendingCount, int CategoryCount, int ResultCount);

public record CategoryDto(int CategoryId, int EventId, string Name, int? MinAge, int? MaxAge, decimal? DistanceKm);

public record EnrolmentDto(int EnrolmentId, int ParticipantId, string ParticipantName, int EventId, string EventName,
    DateTime EventDate, int CategoryId, string CategoryName, string Status, DateTime EnrolmentDate);

public record ResultDto(int ResultId, int EnrolmentId, int EventId, string EventName, DateTime EventDate,
    string CategoryName, string ParticipantName, TimeSpan FinishTime, int FinishPosition, int TotalFinishers);

// Request payloads sent to the API.
public record EventPayload(string Name, string? Description, DateTime EventDate, string Location, decimal DistanceKm, int EventTypeId);
public record CategoryPayload(string Name, int? MinAge, int? MaxAge, decimal? DistanceKm);
public record ResultPayload(TimeSpan FinishTime, int FinishPosition, int TotalFinishers);
public record RegisterPayload(string FirstName, string LastName, string Email, string Password, string Role, string? PhoneNumber);
public record ProfilePayload(string FirstName, string LastName, string? PhoneNumber);
