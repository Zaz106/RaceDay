using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.Api.Contracts;
using RaceDay.Api.Data;
using RaceDay.Api.Models;
namespace RaceDay.Api.Controllers;
[Route("api/auth")]
public class AuthController(RaceDayDbContext db, IPasswordHasher<User> hasher) : ApiController
{
    /// <summary>Register either planned role; returns a user summary without the password. Login separately.</summary>
    [HttpPost("register"), ProducesResponseType<UserResponse>(201), ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(x => x.Email == email)) return Failure(409, "Email already registered.");
        var user = new User { FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim(),
            Email = email, Role = request.Role, PhoneNumber = request.PhoneNumber?.Trim() };
        user.PasswordHash = hasher.HashPassword(user, request.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return StatusCode(201, UserResponse.From(user));
    }
    /// <summary>Login with email and password; stores user ID and role server-side. Swagger automatically sends the session cookie.</summary>
    [HttpPost("login"), ProducesResponseType<UserResponse>(200), ProducesResponseType<ProblemDetails>(401)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == request.Email.Trim().ToLowerInvariant());
        if (user is null) return Failure(401, "Invalid email or password.");
        PasswordVerificationResult verification;
        try { verification = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password); }
        catch (FormatException) { verification = PasswordVerificationResult.Failed; }
        if (verification == PasswordVerificationResult.Failed) return Failure(401, "Invalid email or password.");
        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = hasher.HashPassword(user, request.Password);
            await db.SaveChangesAsync();
        }
        HttpContext.Session.Clear();
        HttpContext.Session.SetInt32("UserId", user.UserId);
        HttpContext.Session.SetString("Role", user.Role);
        return Ok(UserResponse.From(user));
    }
    /// <summary>Clear the authenticated session; subsequent protected requests return 401.</summary>
    [Authorize, HttpPost("logout"), ProducesResponseType(200)]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        Response.Cookies.Delete("RaceDay.Session");
        return Ok(new { message = "Logged out." });
    }
}
