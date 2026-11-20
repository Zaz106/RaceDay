using System.ComponentModel.DataAnnotations;

namespace RaceDay.Web.Models.Forms;

// Form models only check that input is well formed (so users get quick feedback).
// The API remains the authority for every business rule.

public class LoginForm
{
    [Required(ErrorMessage = "Enter your email address."), EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Enter your password."), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public class RegisterForm
{
    [Required(ErrorMessage = "Enter your first name."), StringLength(50, ErrorMessage = "First name can be at most 50 characters."), Display(Name = "First name")]
    public string FirstName { get; set; } = "";

    [Required(ErrorMessage = "Enter your last name."), StringLength(50, ErrorMessage = "Last name can be at most 50 characters."), Display(Name = "Last name")]
    public string LastName { get; set; } = "";

    [Required(ErrorMessage = "Enter your email address."), EmailAddress(ErrorMessage = "Enter a valid email address."), StringLength(100)]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Choose a password."), StringLength(128, MinimumLength = 8, ErrorMessage = "Use at least 8 characters."), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Repeat your password."), Compare(nameof(Password), ErrorMessage = "The passwords do not match."), DataType(DataType.Password), Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = "";

    [Required(ErrorMessage = "Choose how you will use RaceDay."), RegularExpression("^(Organiser|Participant)$", ErrorMessage = "Choose Participant or Organiser.")]
    public string Role { get; set; } = "Participant";

    [StringLength(20, ErrorMessage = "Phone number can be at most 20 characters."), Phone(ErrorMessage = "Enter a valid phone number."), Display(Name = "Phone number (optional)")]
    public string? PhoneNumber { get; set; }
}

public class ProfileForm
{
    [Required(ErrorMessage = "Enter your first name."), StringLength(50, ErrorMessage = "First name can be at most 50 characters."), Display(Name = "First name")]
    public string FirstName { get; set; } = "";

    [Required(ErrorMessage = "Enter your last name."), StringLength(50, ErrorMessage = "Last name can be at most 50 characters."), Display(Name = "Last name")]
    public string LastName { get; set; } = "";

    [StringLength(20, ErrorMessage = "Phone number can be at most 20 characters."), Phone(ErrorMessage = "Enter a valid phone number."), Display(Name = "Phone number")]
    public string? PhoneNumber { get; set; }
}

public class EventForm
{
    [Required(ErrorMessage = "Enter the event name."), StringLength(100, ErrorMessage = "The name can be at most 100 characters.")]
    public string Name { get; set; } = "";

    [StringLength(1000, ErrorMessage = "The description can be at most 1000 characters.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Choose the start date and time."), Display(Name = "Start date and time (SAST)")]
    public DateTime? EventDate { get; set; }

    [Required(ErrorMessage = "Enter the location."), StringLength(150, ErrorMessage = "The location can be at most 150 characters.")]
    public string Location { get; set; } = "";

    [Required(ErrorMessage = "Enter the distance."), Range(typeof(decimal), "0.01", "9999.99", ErrorMessage = "Distance must be between 0.01 and 9999.99 km."), Display(Name = "Distance (km)")]
    public decimal? DistanceKm { get; set; }

    [Range(1, 3, ErrorMessage = "Choose an event type."), Display(Name = "Event type")]
    public int EventTypeId { get; set; } = 1;

    [Display(Name = "Banner image")]
    public IFormFile? Banner { get; set; }
}

public class CategoryForm
{
    [Required(ErrorMessage = "Enter a category name."), StringLength(50, ErrorMessage = "The name can be at most 50 characters.")]
    public string Name { get; set; } = "";

    [Range(0, 150, ErrorMessage = "Minimum age must be between 0 and 150."), Display(Name = "Minimum age")]
    public int? MinAge { get; set; }

    [Range(0, 150, ErrorMessage = "Maximum age must be between 0 and 150."), Display(Name = "Maximum age")]
    public int? MaxAge { get; set; }

    [Range(typeof(decimal), "0.01", "9999.99", ErrorMessage = "Distance must be between 0.01 and 9999.99 km."), Display(Name = "Distance (km)")]
    public decimal? DistanceKm { get; set; }
}

public class ResultForm
{
    public int EventId { get; set; }
    public int EnrolmentId { get; set; }
    public int? ResultId { get; set; }

    [Required(ErrorMessage = "Enter the finish time as h:mm:ss.")]
    public string FinishTime { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Enter the finishing position.")]
    public int FinishPosition { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Enter the total number of finishers.")]
    public int TotalFinishers { get; set; }
}
