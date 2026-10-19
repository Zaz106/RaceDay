using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
namespace RaceDay.Api.Controllers;
[ApiController, Produces("application/json")]
public abstract class ApiController : ControllerBase
{
    protected int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    protected ObjectResult Failure(int status, string detail) => Problem(statusCode: status, detail: detail);
}
