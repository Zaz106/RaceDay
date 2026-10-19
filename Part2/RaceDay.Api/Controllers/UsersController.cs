using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RaceDay.Api.Contracts;
using RaceDay.Api.Data;
namespace RaceDay.Api.Controllers;
[Authorize, Route("api/users/me")]
public class UsersController(RaceDayDbContext db) : ApiController
{
    /// <summary>View your own profile. Password hashes are never returned.</summary>
    [HttpGet, ProducesResponseType<UserResponse>(200)]
    public async Task<IActionResult> Get()
    {
        var user = await db.Users.FindAsync(CurrentUserId);
        return user is null ? Unauthorized() : Ok(UserResponse.From(user));
    }
    /// <summary>Update your name and phone number; role and email cannot be changed.</summary>
    [HttpPut, ProducesResponseType<UserResponse>(200)]
    public async Task<IActionResult> Update(ProfileRequest request)
    {
        var user = await db.Users.FindAsync(CurrentUserId);
        if (user is null) return Unauthorized();
        user.FirstName = request.FirstName.Trim(); user.LastName = request.LastName.Trim();
        user.PhoneNumber = request.PhoneNumber?.Trim();
        await db.SaveChangesAsync();
        return Ok(UserResponse.From(user));
    }
}
