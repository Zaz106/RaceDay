using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
namespace RaceDay.Api.Infrastructure;
public class SwaggerResponses : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.ApiDescription.HttpMethod is "POST" or "PUT")
            operation.Responses.TryAdd("400", new OpenApiResponse { Description = "Invalid request fields or business rule." });
        var auth = context.MethodInfo.GetCustomAttributes(true).OfType<AuthorizeAttribute>()
            .Concat(context.MethodInfo.DeclaringType!.GetCustomAttributes(true).OfType<AuthorizeAttribute>()).ToArray();
        if (auth.Length == 0) return;
        operation.Responses.TryAdd("401", new OpenApiResponse { Description = "No active session. Login first in this Swagger browser." });
        if (auth.Any(a => a.Roles is not null))
            operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Wrong role or record belongs to another user." });
        operation.Description = (operation.Description ?? "") + " Required role: " +
            (auth.FirstOrDefault(a => a.Roles is not null)?.Roles ?? "Any authenticated user") + ".";
    }
}
