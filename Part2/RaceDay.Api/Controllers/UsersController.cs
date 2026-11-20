using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RaceDay.Api.Contracts;
using RaceDay.Api.Data;
using RaceDay.Api.Storage;
namespace RaceDay.Api.Controllers;
[Authorize, Route("api/users/me")]
public class UsersController(RaceDayDbContext db, IImageStorage storage) : ApiController
{
    /// <summary>Upload or replace your profile picture (JPG, PNG or WEBP, max 5 MB). Stored in Azure Blob Storage; the URL is saved on your profile.</summary>
    [HttpPost("picture"), Consumes("multipart/form-data"), ProducesResponseType<UserResponse>(200), ProducesResponseType<ProblemDetails>(503)]
    public async Task<IActionResult> UploadPicture(IFormFile file, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([CurrentUserId], ct);
        if (user is null) return Unauthorized();
        var (url, error) = await ImageUploads.StoreAsync(this, storage, file, "profiles", ct);
        if (error is not null) return error;
        var previous = user.ProfilePictureUrl;
        user.ProfilePictureUrl = url;
        try { await db.SaveChangesAsync(CancellationToken.None); }
        catch { await storage.DeleteAsync(url, CancellationToken.None); throw; }
        await storage.DeleteAsync(previous, CancellationToken.None);
        return Ok(UserResponse.From(user));
    }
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
