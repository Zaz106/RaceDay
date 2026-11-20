using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RaceDay.Api.Contracts;
using RaceDay.Api.Data;
using RaceDay.Api.Storage;

namespace RaceDay.Tests;

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    public FakeImageStorage Storage { get; } = new();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        connection.Open();
        connection.CreateFunction("SYSUTCDATETIME", () => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.fffffff"));
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<RaceDayDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<RaceDayDbContext>>();
            services.AddDbContext<RaceDayDbContext>(o => o.UseSqlite(connection));
            services.RemoveAll<IImageStorage>();
            services.AddSingleton<IImageStorage>(Storage);
        });
    }
    public HttpClient Browser()
    {
        var client = CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        using var scope = Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<RaceDayDbContext>().Database.EnsureCreated();
        return client;
    }
    public async Task<HttpClient> LoginAs(string role)
    {
        var client = Browser();
        var email = $"{Guid.NewGuid():N}@example.com";
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Jarred", "Tester", email, "TestPass123!", role, null));
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
        (await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "TestPass123!"))).EnsureSuccessStatusCode();
        return client;
    }
    public static EventRequest Event(DateTime? date = null) => new("Jarred's Road Race", "Community run", date ?? DateTime.UtcNow.AddDays(30), "Durban", 10m, 1);
    public static async Task<(int EventId, int CategoryId)> CreateEvent(HttpClient organiser)
    {
        var ev = await (await organiser.PostAsJsonAsync("/api/events", Event())).Content.ReadFromJsonAsync<EventResponse>();
        Assert.NotNull(ev);
        var category = await (await organiser.PostAsJsonAsync($"/api/events/{ev.EventId}/categories", new CategoryRequest("Open", 18, 99, 10))).Content.ReadFromJsonAsync<CategoryResponse>();
        Assert.NotNull(category);
        return (ev.EventId, category.CategoryId);
    }
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) connection.Dispose();
    }
}
