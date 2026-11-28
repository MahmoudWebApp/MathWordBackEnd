using MathWorldAPI.Data;
using MathWorldAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace MathWorldAPI.Services;

// Every problem observes both its grade-wide and topic-specific generation.
// Read before loading progress; verify again while holding the learner lock.
// A reset of an empty topic still rotates its generation.
public static class PracticeCycleVersions
{
    public static bool Required(IConfiguration config)=>config.GetValue<bool>("PracticeCycles:RequireCycleSnapshot");

    public static async Task<string> ReadAsync(AppDbContext db,int userId,int stageId,int scopeId,int categoryId,CancellationToken ct)
    {
        var rows=await db.Set<PracticeCycleGeneration>().AsNoTracking()
            .Where(x=>x.UserId==userId&&x.StageId==stageId&&x.PracticeScopeId==scopeId&&(x.CategoryId==0||x.CategoryId==categoryId))
            .ToListAsync(ct);
        var grade=rows.SingleOrDefault(x=>x.CategoryId==0)?.Generation??Guid.Empty;
        var topic=rows.SingleOrDefault(x=>x.CategoryId==categoryId)?.Generation??Guid.Empty;
        return grade.ToString("N")+":"+topic.ToString("N");
    }

    public static async Task RotateAsync(AppDbContext db,int userId,int stageId,int scopeId,int categoryId,CancellationToken ct)
    {
        // Must execute inside the existing learner-serialized reset transaction.
        var row=await db.Set<PracticeCycleGeneration>().SingleOrDefaultAsync(x=>x.UserId==userId&&x.StageId==stageId&&x.PracticeScopeId==scopeId&&x.CategoryId==categoryId,ct);
        if(row is null)
        {
            row=new PracticeCycleGeneration{UserId=userId,StageId=stageId,PracticeScopeId=scopeId,CategoryId=categoryId,Generation=Guid.NewGuid()};
            db.Add(row);
        }
        else row.Generation=Guid.NewGuid();
        await db.SaveChangesAsync(ct);
    }

    public static async Task<bool> MatchesAsync(AppDbContext db,IConfiguration config,int userId,int stageId,int scopeId,int categoryId,string? expected,CancellationToken ct)
    {
        if(expected is null)return !Required(config);
        return string.Equals(expected,await ReadAsync(db,userId,stageId,scopeId,categoryId,ct),StringComparison.Ordinal);
    }
}
