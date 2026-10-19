using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using RaceDay.Api.Contracts;
using RaceDay.Api.Data;
using RaceDay.Api.Models;
namespace RaceDay.Tests;
public class AuthTests
{
    [Theory]
    [InlineData("Organiser")]
    [InlineData("Participant")]
    public async Task Jarred_can_register_login_update_profile_and_logout(string role)
    {
        using var factory = new ApiFactory();
        using var client = factory.Browser();
        var request = new RegisterRequest("Jarred", "Tester", "JARRED@example.com", "TestPass123!", role, null);
        var registered = await client.PostAsJsonAsync("/api/auth/register", request);
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);
        Assert.DoesNotContain("password", await registered.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/users/me")).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var user = scope.ServiceProvider.GetRequiredService<RaceDayDbContext>().Users.Single();
            Assert.NotEqual(request.Password, user.PasswordHash);
            Assert.Equal(PasswordVerificationResult.Success, new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, request.Password));
        }
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/auth/register", request with { Email = "jarred@example.com" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(request.Email, "WrongPassword"))).StatusCode);
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(request.Email, request.Password));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Contains("httponly", string.Join(";", login.Headers.GetValues("Set-Cookie")), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(role, (await client.GetFromJsonAsync<UserResponse>("/api/users/me"))!.Role);
        var update = await client.PutAsJsonAsync("/api/users/me", new ProfileRequest("Jarred Updated", "Tester", "0812345678"));
        Assert.Equal("Jarred Updated", (await update.Content.ReadFromJsonAsync<UserResponse>())!.FirstName);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/users/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
    }
    [Theory]
    [InlineData("Admin", "GoodPass123!", "ok@example.com")]
    [InlineData("Participant", "short", "ok@example.com")]
    [InlineData("Participant", "GoodPass123!", "invalid")]
    public async Task Jarred_cannot_register_invalid_details(string role, string password, string email)
    {
        using var factory = new ApiFactory(); using var client = factory.Browser();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Jarred", "Tester", email, password, role, null))).StatusCode);
    }
    [Fact]
    public async Task Jarred_cannot_login_with_unknown_email()
    {
        using var factory = new ApiFactory(); using var client = factory.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("missing@example.com", "Password123!"))).StatusCode);
    }
}
