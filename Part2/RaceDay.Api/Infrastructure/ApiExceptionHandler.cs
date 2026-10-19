using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
namespace RaceDay.Api.Infrastructure;
public class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        // Database constraints are the final guard against concurrent duplicate writes.
        var conflict = exception is DbUpdateException && exception.InnerException is SqlException sql && sql.Number is 2601 or 2627 or 547;
        var status = conflict ? 409 : 500;
        logger.LogError(exception, "API request failed with status {Status}", status);
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ProblemDetails { Status = status,
            Title = conflict ? "Conflicting database operation" : "An unexpected error occurred",
            Detail = conflict ? "The record already exists or is referenced by another record." : "Please retry the request. See server logs for diagnostics." }, cancellationToken);
        return true;
    }
}
