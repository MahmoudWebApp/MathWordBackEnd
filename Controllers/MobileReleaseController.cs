using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using MathWorldAPI.Data;
using MathWorldAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace MathWorldAPI.Controllers;

[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MobileReleaseController(AppDbContext db, IMemoryCache cache) : ControllerBase
{
    public sealed record ReleasePolicy
    {
        public bool Enabled { get; init; }
        public string LatestVersion { get; init; } = "";
        public int LatestBuild { get; init; }
        public int MinimumBuild { get; init; }
        public string StoreUrl { get; init; } = "";
        public bool StoreConfirmed { get; init; }
        public string NotesAr { get; init; } = "";
        public string NotesEn { get; init; } = "";
        public bool Maintenance { get; init; }
        public string MaintenanceAr { get; init; } = "";
        public string MaintenanceEn { get; init; } = "";
    }
    public sealed record SaveRequest(int Revision, ReleasePolicy Policy);
    public sealed class ReleaseRow
    {
        public int Revision { get; set; }
        public string PolicyJson { get; set; } = "{}";
        public int ActorUserId { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }
    private static bool ValidPlatform(string platform) => platform is "android" or "ios";
    private static bool Text(string? s, int max) => s != null && s.Length <= max &&
        !s.Any(c => char.IsControl(c) && c is not '\n' and not '\r' and not '\t');
    private static bool Store(string platform, string? url)
    {
        if (string.IsNullOrEmpty(url) || url.Length > 500 || !Uri.TryCreate(url, UriKind.Absolute, out var u)
            || u.Scheme != "https" || !u.IsDefaultPort || u.UserInfo.Length != 0 || u.Fragment.Length != 0
            || url.Any(char.IsWhiteSpace) || url.Contains('\\')) return false;
        if (platform == "android")
            return u.Host == "play.google.com" && u.AbsolutePath == "/store/apps/details"
                && Regex.IsMatch(u.Query, @"^\?id=[A-Za-z][A-Za-z0-9_]*(\.[A-Za-z][A-Za-z0-9_]*)+$");
        return u.Host == "apps.apple.com" && Regex.IsMatch(u.AbsolutePath, @"^/([a-z]{2}/)?app/([A-Za-z0-9_-]+/)?id[0-9]+/?$")
            && string.IsNullOrEmpty(u.Query);
    }
    private static bool Valid(string platform, ReleasePolicy? p) =>
        p != null && p.LatestBuild >= 0 && p.MinimumBuild >= 0 && p.MinimumBuild <= p.LatestBuild
        && Text(p.LatestVersion, 40) && Text(p.NotesAr, 1000) && Text(p.NotesEn, 1000)
        && Text(p.MaintenanceAr, 500) && Text(p.MaintenanceEn, 500) && Text(p.StoreUrl, 500)
        && (p.LatestVersion == "" || Regex.IsMatch(p.LatestVersion, @"^[0-9]+\.[0-9]+(\.[0-9]+){0,2}$"))
        && (p.StoreUrl == "" || Store(platform, p.StoreUrl))
        && (!p.Enabled || (p.StoreConfirmed && p.LatestBuild > 0 && p.LatestVersion != "" && Store(platform,p.StoreUrl)
            && !string.IsNullOrWhiteSpace(p.NotesAr) && !string.IsNullOrWhiteSpace(p.NotesEn)))
        && (!p.Maintenance || (!string.IsNullOrWhiteSpace(p.MaintenanceAr) && !string.IsNullOrWhiteSpace(p.MaintenanceEn)));
    private IQueryable<ReleaseRow> Rows(string platform) => db.Database.SqlQuery<ReleaseRow>(
        $"""
        SELECT "Revision", "PolicyJson"::text AS "PolicyJson", "ActorUserId", "CreatedAtUtc"
        FROM public."MobileReleasePolicies" WHERE "Platform"={platform}
        """);
    private Task<ReleaseRow> Latest(string platform,CancellationToken ct) =>
        Rows(platform).OrderByDescending(x=>x.Revision).FirstAsync(ct);
    private static ReleasePolicy Decode(ReleaseRow row)
    {
        try { return JsonSerializer.Deserialize<ReleasePolicy>(row.PolicyJson) ?? new(); }
        catch (JsonException) { return new(); }
    }
    private async Task<int?> Actor(CancellationToken ct)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)) return null;
        return await db.Users.AsNoTracking().AnyAsync(u=>u.Id==id&&u.IsActive&&u.Role=="Admin",ct)?id:null;
    }

    [AllowAnonymous]
    [SupervisorEndpoint]
    [HttpGet("api/mobile/release/{platform}")]
    public async Task<IActionResult> PublicPolicy(string platform,[FromQuery]int build,CancellationToken ct)
    {
        if (!ValidPlatform(platform) || build <= 0) return BadRequest(new { Message="InvalidMobileBuild" });
        var row=await cache.GetOrCreateAsync("mobile-release:"+platform, async entry=>{
            entry.AbsoluteExpirationRelativeToNow=TimeSpan.FromSeconds(30);
            return await Latest(platform,ct);
        });
        var p=Decode(row!);
        // Any malformed policy is ignored rather than locking users out.
        if (!Valid(platform,p)) p=new();
        var action=p.Maintenance?"maintenance":!p.Enabled?"none":
            build<p.MinimumBuild?"required":build<p.LatestBuild?"optional":"none";
        return Ok(new { row!.Revision, Action=action, p.LatestVersion,p.LatestBuild,p.MinimumBuild,
            StoreUrl=p.Enabled?p.StoreUrl:"",p.NotesAr,p.NotesEn,p.MaintenanceAr,p.MaintenanceEn });
    }

    [Authorize(Policy="AdminOnly")]
    [HttpGet("api/admin/mobile/releases/{platform}")]
    public async Task<IActionResult> AdminPolicy(string platform,CancellationToken ct)
    {
        if (!ValidPlatform(platform)) return BadRequest();
        if (await Actor(ct) is null) return Forbid();
        var rows=await Rows(platform).OrderByDescending(x=>x.Revision).Take(50).ToListAsync(ct);
        var row=rows[0];
        return Ok(new { row.Revision, Policy=Decode(row), History=rows.Select(x=>new {
            x.Revision,x.ActorUserId,x.CreatedAtUtc,Policy=Decode(x) }) });
    }

    [Authorize(Policy="AdminOnly")]
    [HttpPut("api/admin/mobile/releases/{platform}")]
    public async Task<IActionResult> Save(string platform,SaveRequest request,CancellationToken ct)
    {
        if (!ValidPlatform(platform) || request.Revision<0 || request.Revision==int.MaxValue || !Valid(platform,request.Policy))
            return BadRequest(new { Message="InvalidMobileReleasePolicy" });
        var actor=await Actor(ct);
        if (!actor.HasValue) return Forbid();
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        await db.Database.SqlQuery<int>($"""SELECT 1 AS "Value" FROM pg_advisory_xact_lock({-987654311},{(platform=="android"?1:2)})""").SingleAsync(ct);
        var row=await Latest(platform,ct);
        if (row.Revision!=request.Revision) return Conflict(new { Message="MobileReleasePolicyChanged" });
        var json=JsonSerializer.Serialize(request.Policy);
        var revision=row.Revision+1;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO public."MobileReleasePolicies" ("Platform","Revision","PolicyJson","ActorUserId","CreatedAtUtc")
            VALUES ({platform},{revision},CAST({json} AS jsonb),{actor.Value},{DateTime.UtcNow})
            """,ct);
        await tx.CommitAsync(ct);
        cache.Remove("mobile-release:"+platform);
        return Ok(new { Revision=revision,request.Policy });
    }
}
