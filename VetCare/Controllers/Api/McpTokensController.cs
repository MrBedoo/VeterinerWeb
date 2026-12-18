using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetCare.Data;
using VetCare.Models.Entities;

namespace VetCare.Controllers.Api;

[ApiController]
[Route("api/mcp-tokens")]
public sealed class McpTokensController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromBody] McpTokenRequest? request)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var requestedLifetime = request?.ExpiresInMinutes ?? 60;
        var lifetime = requestedLifetime is >= 5 and <= 1440 ? requestedLifetime : 60;
        var plainToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(plainToken)));
        db.McpAccessTokens.Add(new McpAccessToken
        {
            UserId = user.Id,
            TokenHash = hash,
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(lifetime)
        });
        await db.SaveChangesAsync();
        return Ok(new
        {
            token = plainToken,
            expiresInMinutes = lifetime,
            authorizationHeader = $"Bearer {plainToken}"
        });
    }
}

public sealed record McpTokenRequest(int? ExpiresInMinutes);
