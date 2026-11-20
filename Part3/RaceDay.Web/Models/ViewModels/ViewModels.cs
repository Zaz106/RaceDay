using RaceDay.Web.Models.Api;
using RaceDay.Web.Models.Forms;

namespace RaceDay.Web.Models.ViewModels;

public record EventCardModel(EventDto Event, string Href, string? EntryStatus = null);

/// <summary>Drives the shared "choose an event" control used by the Categories, Enrolments and Results pages.</summary>
public record EventPickerModel(string Controller, string Heading, string Hint, int? SelectedId, IReadOnlyList<OrganiserEventDto> Events);

public class LandingViewModel
{
    public List<EventDto> Upcoming { get; init; } = [];
}

public class DashboardViewModel
{
    public List<OrganiserEventDto> Events { get; init; } = [];
    public int UpcomingCount => Events.Count(e => !Infrastructure.Display.IsPast(e.EventDate));
    public int TotalEnrolments => Events.Sum(e => e.EnrolmentCount);
    public int PendingCount => Events.Sum(e => e.PendingCount);
    public int ResultsDue => Events.Count(e => Infrastructure.Display.IsPast(e.EventDate) && e.ResultCount < e.EnrolmentCount);
    public OrganiserEventDto? Next => Events.Where(e => !Infrastructure.Display.IsPast(e.EventDate)).OrderBy(e => e.EventDate).FirstOrDefault();
}

public class EventListViewModel
{
    public List<OrganiserEventDto> Events { get; init; } = [];
}

public class EventFormViewModel
{
    public EventForm Form { get; set; } = new();
    public int? EventId { get; set; }
    public string? CurrentBannerUrl { get; set; }
    public bool IsEdit => EventId.HasValue;
}

public class CategoriesViewModel
{
    public EventPickerModel Picker { get; init; } = default!;
    public OrganiserEventDto? Event { get; init; }
    public List<CategoryDto> Categories { get; init; } = [];
    public CategoryForm NewCategory { get; init; } = new();
    public CategoryForm Editing { get; init; } = new();
    public int? EditingId { get; init; }
}

public class EnrolmentRow
{
    public EnrolmentDto Enrolment { get; init; } = default!;
    public ResultDto? Result { get; init; }
}

public class OrganiserEnrolmentsViewModel
{
    public EventPickerModel Picker { get; init; } = default!;
    public OrganiserEventDto? Event { get; init; }
    public List<EnrolmentDto> Enrolments { get; init; } = [];
    public int Confirmed => Enrolments.Count(e => e.Status == EnrolmentStatus.Confirmed);
    public int Pending => Enrolments.Count(e => e.Status == EnrolmentStatus.Pending);
    public int Cancelled => Enrolments.Count(e => e.Status == EnrolmentStatus.Cancelled);
}

public class ResultsEntryViewModel
{
    public EventPickerModel Picker { get; init; } = default!;
    public OrganiserEventDto? Event { get; init; }
    public bool EventFinished { get; init; }
    public List<EnrolmentRow> Rows { get; init; } = [];
    public int DefaultTotal { get; init; }
}

public class ParticipantHomeViewModel
{
    public List<EventDto> Events { get; init; } = [];
    public Dictionary<int, string> EntryStatuses { get; init; } = [];
    public int? Type { get; init; }
    public string? Location { get; init; }
    public DateOnly? Date { get; init; }
    public bool Filtered => Type.HasValue || !string.IsNullOrWhiteSpace(Location) || Date.HasValue;
}

public class ParticipantEventDetailViewModel
{
    public EventDto Event { get; init; } = default!;
    public List<CategoryDto> Categories { get; init; } = [];
    public EnrolmentDto? MyEntry { get; init; }
    public List<ResultDto> Results { get; init; } = [];
    public bool Finished => Infrastructure.Display.IsPast(Event.EventDate);
    public int? SelectedCategoryId { get; init; }
}

public class ProfileViewModel
{
    public UserDto User { get; init; } = default!;
    public ProfileForm Form { get; init; } = new();
}
