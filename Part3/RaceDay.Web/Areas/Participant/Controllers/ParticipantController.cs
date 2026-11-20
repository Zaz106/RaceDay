using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Infrastructure;
using RaceDay.Web.Services;

namespace RaceDay.Web.Areas.Participant.Controllers;

/// <summary>Every Participant page requires a Participant session; Organisers are sent back to their own dashboard.</summary>
[Area("Participant"), RequireRole(SessionUser.Participant)]
public abstract class ParticipantController(RaceDayApiClient api) : RaceDayController(api)
{
}
