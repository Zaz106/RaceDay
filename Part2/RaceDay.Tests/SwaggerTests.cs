using System.Text.Json;
namespace RaceDay.Tests;
public class SwaggerTests
{
    private static string[] PlannedOperations(string file) =>
        File.ReadLines(Path.Combine(AppContext.BaseDirectory, file))
            .Where(line => line.StartsWith("| ") && line.Contains("/api/"))
            .Select(line => line.Split('|', StringSplitOptions.TrimEntries))
            .Select(cells => cells[1].ToLowerInvariant() + " " + cells[2]).ToArray();

    [Fact]
    public async Task Jarred_can_discover_all_25_documented_operations_and_swagger_ui()
    {
        using var factory = new ApiFactory(); using var client = factory.Browser();
        using var json = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"));
        var operations = json.RootElement.GetProperty("paths").EnumerateObject().SelectMany(p => p.Value.EnumerateObject()).ToList();
        Assert.Equal(25, operations.Count);
        // 22 operations from the Part 1 plan plus the 3 documented Part 3 additions.
        var planned = PlannedOperations("api-endpoint-plan.md").Concat(PlannedOperations("part3-api-additions.md")).Order().ToArray();
        Assert.Equal(22, PlannedOperations("api-endpoint-plan.md").Length);
        Assert.Equal(3, PlannedOperations("part3-api-additions.md").Length);
        var actual = json.RootElement.GetProperty("paths").EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject().Select(operation => operation.Name + " " + path.Name)).Order().ToArray();
        Assert.Equal(planned, actual);
        Assert.All(operations, op => Assert.False(string.IsNullOrWhiteSpace(op.Value.GetProperty("summary").GetString())));
        Assert.Contains("Swagger UI", await client.GetStringAsync("/swagger/index.html"));
    }
}
