using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Globalization;
using MathWorldAPI.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MathWorldAPI.Controllers;

[ApiController]
[Authorize(Roles = "Student")]
[Route("api/users/customization")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentCustomizationController(AppDbContext db) : ControllerBase
{
    private static readonly HashSet<string> AvatarKeys = new(StringComparer.Ordinal)
    { "circle", "cube", "diamond", "divide", "hexagon", "infinity", "pi", "plus", "root", "sigma", "square", "triangle" };
    private int UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    private IQueryable<MathWorldAPI.Models.AppUser> Mine() => db.Users.Where(x => x.Id == UserId && x.IsActive && x.Role == "Student");
    public sealed record Customization(string? DisplayName, string? AvatarKey);
    public sealed record Update([StringLength(60)] string? DisplayName, [StringLength(24)] string? AvatarKey);

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var row = await Mine().AsNoTracking().Select(x => new Customization(x.DisplayName, x.AvatarKey)).SingleOrDefaultAsync(ct);
        return row is null ? Unauthorized() : Ok(row);
    }

    [HttpPut]
    public async Task<IActionResult> Put(Update input, CancellationToken ct)
    {
        var name = input.DisplayName?.Trim();
        if (string.IsNullOrEmpty(name)) name = null;
        if (name is not null && (name.Length < 2 || name.Length > 60 || !name.Any(char.IsLetterOrDigit) ||
            name.Any(c => char.IsControl(c) || char.GetUnicodeCategory(c) == UnicodeCategory.Format || c == '<' || c == '>')))
            return BadRequest(new { Code = "InvalidDisplayName" });
        var avatar = input.AvatarKey;
        if (avatar is not null && !AvatarKeys.Contains(avatar))
            return BadRequest(new { Code = "InvalidAvatarKey" });
        var count = await Mine().ExecuteUpdateAsync(s => s.SetProperty(x => x.DisplayName, name)
            .SetProperty(x => x.AvatarKey, avatar), ct);
        return count == 1 ? Ok(new Customization(name, avatar)) : Unauthorized();
    }
}
