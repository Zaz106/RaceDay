using System.ComponentModel.DataAnnotations;
namespace RaceDay.Api.Contracts;

public record RegisterRequest([Required, StringLength(50)] string FirstName,
    [Required, StringLength(50)] string LastName, [Required, EmailAddress, StringLength(100)] string Email,
    [Required, StringLength(128, MinimumLength = 8)] string Password,
    [Required, RegularExpression("^(Organiser|Participant)$")] string Role, [StringLength(20)] string? PhoneNumber);
public record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);
public record ProfileRequest([Required, StringLength(50)] string FirstName,
    [Required, StringLength(50)] string LastName, [StringLength(20)] string? PhoneNumber);
/// <summary>UTC event date; type IDs: 1 Run, 2 Walk, 3 Cycle. Distances use at most two decimal places.</summary>
public record EventRequest([Required, StringLength(100)] string Name, [StringLength(1000)] string? Description,
    DateTime EventDate, [Required, StringLength(150)] string Location,
    [Range(typeof(decimal), "0.01", "9999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] decimal DistanceKm, [Range(1, 3)] int EventTypeId) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (EventDate == default) yield return new("An event date is required.", [nameof(EventDate)]);
        if (decimal.Round(DistanceKm, 2) != DistanceKm) yield return new("Use at most two decimal places.", [nameof(DistanceKm)]);
    }
}
public record CategoryRequest([Required, StringLength(50)] string Name, [Range(0, 150)] int? MinAge,
    [Range(0, 150)] int? MaxAge, [Range(typeof(decimal), "0.01", "9999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] decimal? DistanceKm) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (MinAge > MaxAge) yield return new("Minimum age cannot exceed maximum age.", [nameof(MinAge)]);
        if (DistanceKm.HasValue && decimal.Round(DistanceKm.Value, 2) != DistanceKm)
            yield return new("Use at most two decimal places.", [nameof(DistanceKm)]);
    }
}
public record EnrolmentRequest([Range(1, int.MaxValue)] int CategoryId);
/// <summary>FinishTime uses hh:mm:ss and must be greater than zero and less than 24 hours (SQL TIME).</summary>
public record ResultRequest(TimeSpan FinishTime, [Range(1, int.MaxValue)] int FinishPosition,
    [Range(1, int.MaxValue)] int TotalFinishers) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (FinishTime <= TimeSpan.Zero || FinishTime >= TimeSpan.FromDays(1))
            yield return new("Finish time must be positive and less than 24 hours.", [nameof(FinishTime)]);
        if (FinishPosition > TotalFinishers) yield return new("Position cannot exceed total finishers.", [nameof(FinishPosition)]);
    }
}

