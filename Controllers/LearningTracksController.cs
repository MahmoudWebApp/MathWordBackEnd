using System.Security.Claims;
using MathWorldAPI.Data;
using MathWorldAPI.Models;
using MathWorldAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MathWorldAPI.Controllers;

[ApiController]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class LearningTracksController(AppDbContext db,LearningTrackService tracks,ProblemCategoryAccessService access):ControllerBase
{
    [AllowAnonymous]
    [HttpGet("api/stages/{stageId:int}/tracks")]
    public async Task<IActionResult> List(int stageId,CancellationToken ct)
    {
        var result=new List<object>();
        if(!tracks.Enabled)
        {
            if(!await db.EducationalStages.AnyAsync(s=>s.Id==stageId,ct))return NotFound();
            return Ok(new{Enabled=false,Items=result});
        }

        // Aggregate by narrow integer keys before projecting bilingual metadata.
        // Keep the exact shared membership rule, distinct counts and free ordering.
        // Only the empty-result path needs a separate stage existence check.
        var visible=db.LearningTracks.AsNoTracking().Where(t=>t.StageId==stageId&&t.IsPublished);
        var coverage=from link in tracks.ValidLinks()
            where visible.Any(t=>t.Id==link.TrackId)
            group link by new{link.TrackId,link.CategoryId} into g
            select new{g.Key.TrackId,g.Key.CategoryId,
                Problems=g.Select(x=>x.ProblemId).Distinct().Count(),
                Skills=g.Select(x=>x.SkillId).Distinct().Count()};
        var rows=await (from c in coverage
            join t in visible on c.TrackId equals t.Id
            join category in db.Categories.AsNoTracking() on c.CategoryId equals category.Id
            select new{Key=new{t.Id,t.StageId,t.Code,t.Kind,t.NameAr,t.NameEn,t.DescriptionAr,t.DescriptionEn,t.SortOrder,
                CategoryId=category.Id,category.Order},c.Problems,c.Skills}).ToListAsync(ct);
        if(rows.Count==0&&!await db.EducationalStages.AnyAsync(s=>s.Id==stageId,ct))return NotFound();
        var labels = await DutchContent.Labels(HttpContext, db, "LearningTracks", rows.Select(r => r.Key.Id));
        foreach(var group in rows.GroupBy(row=>row.Key.Id)
            .OrderBy(g=>g.First().Key.SortOrder).ThenBy(g=>g.Key))
        {
            var t=group.First().Key;
            var nl = labels.GetValueOrDefault(t.Id);
            result.Add(new{t.Id,NameNl=nl?.Name,DescriptionNl=nl?.Description,t.StageId,t.Code,t.Kind,t.NameAr,t.NameEn,t.DescriptionAr,t.DescriptionEn,t.SortOrder,
                ProblemsCount=group.Sum(x=>x.Problems),CategoriesCount=group.Count(),SkillsCount=group.Sum(x=>x.Skills),
                FreeProblemsCount=group.OrderBy(x=>x.Key.Order).ThenBy(x=>x.Key.CategoryId)
                    .Take(CategoryAccessPolicy.DefaultFreeCategoriesPerStage).Sum(x=>x.Problems)});
        }
        return Ok(new{Enabled=true,Items=result});
    }
    [AllowAnonymous]
    [HttpGet("api/learning-tracks/{id:int}")]
    public async Task<IActionResult> Detail(int id,CancellationToken ct)
    {
        if(!tracks.Enabled)return NotFound();
        // Resolve visible track metadata and category coverage together.
        // The link query has one row per valid primary-mapped problem.
        var links=tracks.ValidLinks().Where(l=>l.TrackId==id);
        var rows=await (from link in links
            join t in db.LearningTracks.AsNoTracking() on link.TrackId equals t.Id
            join c in db.Categories.AsNoTracking() on link.CategoryId equals c.Id
            where t.IsPublished
            group link by new {TrackId=t.Id,t.StageId,t.Code,t.Kind,
                TrackNameAr=t.NameAr,TrackNameEn=t.NameEn,
                TrackDescriptionAr=t.DescriptionAr,TrackDescriptionEn=t.DescriptionEn,
                c.Id,c.NameAr,c.NameEn,c.DescriptionAr,c.DescriptionEn,c.Icon,c.Order} into g
            orderby g.Key.Order,g.Key.Id
            select new {g.Key,ProblemsCount=g.Count()}).ToListAsync(ct);
        if(rows.Count==0)return NotFound();
        var trackMetadata=rows[0].Key;
        var trackNames = await DutchContent.Labels(HttpContext, db, "LearningTracks", [id]);
        var trackNl = trackNames.GetValueOrDefault(id);
        var categoryNames = await DutchContent.Labels(HttpContext, db, "Categories", rows.Select(r => r.Key.Id));
        var categories=rows.Select((r,index)=>new {r.Key.Id,r.Key.NameAr,r.Key.NameEn,
            NameNl=categoryNames.GetValueOrDefault(r.Key.Id)?.Name,
            DescriptionNl=categoryNames.GetValueOrDefault(r.Key.Id)?.Description,
            r.Key.DescriptionAr,r.Key.DescriptionEn,r.Key.Icon,
            IsFree=index<CategoryAccessPolicy.DefaultFreeCategoriesPerStage,r.ProblemsCount}).ToList();

        // Preserve secondary skill visibility: every published track skill
        // mapped to a valid problem in its category, not just primary skills.
        var skillIds=(from link in links
            join ps in db.CurriculumProblemSkills.AsNoTracking() on link.ProblemId equals ps.ProblemId
            join s in db.CurriculumSkills.AsNoTracking() on ps.SkillId equals s.Id
            join ts in db.LearningTrackSkills.AsNoTracking()
                on new {link.TrackId,ps.SkillId} equals new {ts.TrackId,ts.SkillId}
            where s.IsPublished&&s.Domain.IsPublished&&s.CategoryId==link.CategoryId
            select s.Id).Distinct();
        var skills=await db.CurriculumSkills.AsNoTracking().Where(s=>skillIds.Contains(s.Id))
            .OrderBy(s=>s.SortOrder).ThenBy(s=>s.Id)
            .Select(s=>new{s.Id,s.CategoryId,s.NameAr,s.NameEn,s.DescriptionAr,s.DescriptionEn}).ToListAsync(ct);
        var examples=await tracks.ValidProblems(id).OrderBy(p=>p.Id).Take(6)
            .Select(p=>new{p.Id,p.CategoryId,p.TitleAr,p.TitleEn}).ToListAsync(ct);
        var skillNames = await DutchContent.Labels(HttpContext, db, "CurriculumSkills", skills.Select(s => s.Id));
        var exampleNames = await DutchContent.Titles(HttpContext, db, examples.Select(p => p.Id));
        return Ok(new{Track=new{Id=trackMetadata.TrackId,NameNl=trackNl?.Name,DescriptionNl=trackNl?.Description,trackMetadata.StageId,trackMetadata.Code,trackMetadata.Kind,NameAr=trackMetadata.TrackNameAr,NameEn=trackMetadata.TrackNameEn,
            DescriptionAr=trackMetadata.TrackDescriptionAr,DescriptionEn=trackMetadata.TrackDescriptionEn},
            Categories=categories,
            Skills=skills.Select(s => new { s.Id,s.CategoryId,s.NameAr,s.NameEn,s.DescriptionAr,s.DescriptionEn,
                NameNl=skillNames.GetValueOrDefault(s.Id)?.Name, DescriptionNl=skillNames.GetValueOrDefault(s.Id)?.Description }),
            Examples=examples.Select(p => new { p.Id,p.CategoryId,p.TitleAr,p.TitleEn,TitleNl=exampleNames.GetValueOrDefault(p.Id) })});
    }
    [Authorize(Roles="Student")]
    [HttpGet("api/users/learning-track")]
    public async Task<IActionResult> Selection(CancellationToken ct)
    {
        var uid=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user=await db.Users.AsNoTracking().SingleAsync(x=>x.Id==uid,ct);
        var stage=await LegacyLearningStage.EffectiveIdForUserAsync(db,user.CurrentStageId,user.CreatedAt,ct);
        var t=tracks.Enabled&&user.CurrentTrackId.HasValue?await tracks.VisibleTracks()
            .SingleOrDefaultAsync(x=>x.Id==user.CurrentTrackId&&x.StageId==stage,ct):null;
        return Ok(new{Enabled=tracks.Enabled,StageId=stage,TrackId=t?.Id,Track=t});
    }
    public sealed record SelectInput(int TrackId);
    [Authorize(Roles="Student")]
    [HttpPut("api/users/learning-track")]
    public async Task<IActionResult> Select(SelectInput input,CancellationToken ct)
    {
        if(!tracks.Enabled)return Conflict(new{Message="TracksDisabled"});
        var uid=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        await db.Database.SqlQuery<int>($"SELECT 1 AS \"Value\" FROM pg_advisory_xact_lock({-987654320}, {uid})").SingleAsync(ct);
        var t=await tracks.VisibleTracks().SingleOrDefaultAsync(x=>x.Id==input.TrackId,ct);
        if(t is null)return NotFound();
        // Atomic stage + track selection; no progress is modified.
        var n=await db.Users.Where(x=>x.Id==uid&&x.IsActive&&x.Role=="Student")
            .ExecuteUpdateAsync(x=>x.SetProperty(u=>u.CurrentStageId,t.StageId).SetProperty(u=>u.CurrentTrackId,t.Id),ct);
        if(n!=1)return Unauthorized();
        await tx.CommitAsync(ct);
        return Ok(new{Enabled=true,StageId=t.StageId,TrackId=t.Id});
    }
    [Authorize(Roles="Student")]
    [HttpGet("api/users/learning-tracks/{id:int}/categories/{categoryId:int}/problems")]
    public async Task<IActionResult> PracticeCatalog(int id,int categoryId,[FromQuery]int page=1,[FromQuery]bool hideSolved=false,CancellationToken ct=default,[FromQuery]int pageSize=5,[FromQuery]string? q=null)
    {
        if(!tracks.Enabled)return NotFound();
        if(page is <1 or >10000 || pageSize is <1 or >50 || q?.Length>120)return BadRequest();
        var t=await tracks.VisibleTracks().SingleOrDefaultAsync(x=>x.Id==id,ct);
        if(t is null)return NotFound();
        var allowed=await access.GetAllowedCategoryIdsAsync(User,ct)??new List<int>();
        if(!allowed.Contains(categoryId))return StatusCode(403,new{Message="CategoryLocked"});
        var uid=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if(!await db.Users.AsNoTracking().AnyAsync(u=>u.Id==uid&&u.IsActive&&u.Role=="Student"&&u.CurrentStageId==t.StageId&&u.CurrentTrackId==id,ct))
            return StatusCode(403,new{Message="CurrentTrackOnly"});
        var categoryProblems=tracks.ValidProblems(id).Where(p=>p.CategoryId==categoryId);
        var valid=categoryProblems;
        var scopedProgress=TrackPractice.For(db,TrackPractice.Scope(HttpContext.RequestServices.GetRequiredService<IConfiguration>(),id));
        if(hideSolved)valid=valid.Where(p=>!scopedProgress.Any(x=>x.UserId==uid&&x.ProblemId==p.Id&&x.IsSolved));
        var term=q?.Trim();
        if(!string.IsNullOrEmpty(term))
        {
            // Search only the already-authorized track/category, before paging.
            var pattern="%"+term.Replace("!","!!").Replace("%","!%").Replace("_","!_")+"%";
            valid=valid.Where(p=>EF.Functions.ILike(p.TitleAr,pattern,"!")||
                EF.Functions.ILike(p.TitleEn,pattern,"!")||
                EF.Functions.ILike(p.QuestionTextAr,pattern,"!")||
                EF.Functions.ILike(p.QuestionTextEn,pattern,"!"));
        }
        var total=await valid.CountAsync(ct);
        // A nonempty filtered count also proves category membership. Only an
        // empty filtered result needs the original existence check to distinguish
        // a valid empty search (200) from an unavailable category (404).
        if(total==0 && ((!hideSolved&&string.IsNullOrEmpty(term)) ||
            !await categoryProblems.AnyAsync(ct)))return NotFound();
        if(total==0 || (page-1)*pageSize>=total)
            return Ok(new{TrackId=id,CategoryId=categoryId,Total=total,Page=page,PageSize=pageSize,Items=Array.Empty<object>()});
        // Unique (UserId, ProblemId, PracticeScopeId) guarantees at most one
        // matching progress row. Reuse it for ordering and both status flags.
        // Favorites remain global (legacy scope), independent of track progress.
        var learnerProgress=scopedProgress.AsNoTracking().Where(x=>x.UserId==uid);
        var withProgress=from p in valid
            join state in learnerProgress on p.Id equals state.ProblemId into states
            from state in states.DefaultIfEmpty()
            select new {Problem=p,IsSolved=state!=null&&state.IsSolved,
                HasAttempted=state!=null&&state.Attempts>0};
        var items=await withProgress.OrderBy(x=>x.IsSolved).ThenBy(x=>x.Problem.Id)
            .Skip((page-1)*pageSize).Take(pageSize)
            .Select(x=>new{x.Problem.Id,x.Problem.CategoryId,x.Problem.TitleAr,x.Problem.TitleEn,
                x.Problem.Points,x.Problem.StageId,
                CategoryNameAr=x.Problem.Category.NameAr,CategoryNameEn=x.Problem.Category.NameEn,
                StageNameAr=x.Problem.Stage.NameAr,StageNameEn=x.Problem.Stage.NameEn,
                x.IsSolved,x.HasAttempted,
                IsFavorite=db.UserProgresses.AsNoTracking().Any(f=>f.UserId==uid&&f.ProblemId==x.Problem.Id&&f.IsFavorite)})
            .ToListAsync(ct);
        var titles = await DutchContent.Titles(HttpContext, db, items.Select(p => p.Id));
        return Ok(new{TrackId=id,CategoryId=categoryId,Total=total,Page=page,PageSize=pageSize,
            Items=items.Select(p => new { p.Id,p.CategoryId,p.TitleAr,p.TitleEn,TitleNl=titles.GetValueOrDefault(p.Id),
                p.Points,p.StageId,p.CategoryNameAr,p.CategoryNameEn,p.StageNameAr,p.StageNameEn,
                p.IsSolved,p.HasAttempted,p.IsFavorite })});
    }

    // Stable continuation independent of mutable unsolved-first pagination.
    [Authorize(Roles="Student")]
    [HttpGet("api/users/learning-tracks/{id:int}/categories/{categoryId:int}/next")]
    public async Task<IActionResult> NextProblem(int id,int categoryId,[FromQuery]int afterProblemId,CancellationToken ct)
    {
        if(afterProblemId<=0)return BadRequest();
        if(!tracks.Enabled)return NotFound();
        var t=await tracks.VisibleTracks().SingleOrDefaultAsync(x=>x.Id==id,ct);
        if(t is null)return NotFound();
        var allowed=await access.GetAllowedCategoryIdsAsync(User,ct)??new List<int>();
        if(!allowed.Contains(categoryId))return StatusCode(403,new{Message="CategoryLocked"});
        var uid=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if(!await db.Users.AsNoTracking().AnyAsync(u=>u.Id==uid&&u.IsActive&&u.Role=="Student"&&u.CurrentStageId==t.StageId&&u.CurrentTrackId==id,ct))
            return StatusCode(403,new{Message="CurrentTrackOnly"});
        var valid=tracks.ValidProblems(id).Where(p=>p.CategoryId==categoryId);
        if(!await valid.AnyAsync(p=>p.Id==afterProblemId,ct))return NotFound();
        var progress=TrackPractice.For(db,TrackPractice.Scope(HttpContext.RequestServices.GetRequiredService<IConfiguration>(),id));
        var eligible=valid.Where(p=>p.Id!=afterProblemId&&!progress.Any(x=>x.UserId==uid&&x.ProblemId==p.Id&&(x.IsSolved||(x.Attempts>0&&!x.IsInErrorNotebook))));
        var next=await eligible
            .OrderBy(p=>progress.Any(x=>x.UserId==uid&&x.ProblemId==p.Id&&x.Attempts>0))
            .ThenBy(p=>p.Id<=afterProblemId).ThenBy(p=>p.Id)
            .Select(p=>new{p.Id,p.CategoryId,p.TitleAr,p.TitleEn,
                RequiresRetry=progress.Any(x=>x.UserId==uid&&x.ProblemId==p.Id&&x.Attempts>0&&x.IsInErrorNotebook)})
            .FirstOrDefaultAsync(ct);
        var titles = await DutchContent.Titles(HttpContext, db, next == null ? Array.Empty<int>() : new[] { next.Id });
        return Ok(new{TrackId=id,CategoryId=categoryId,HasNext=next!=null,Problem=next == null ? null :
            new { next.Id,next.CategoryId,next.TitleAr,next.TitleEn,TitleNl=titles.GetValueOrDefault(next.Id),next.RequiresRetry }});
    }

    [Authorize(Roles="Student")]
    [HttpGet("api/users/learning-tracks/continue")]
    public async Task<IActionResult> Continue(CancellationToken ct)
    {
        var uid=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user=await db.Users.AsNoTracking().SingleAsync(x=>x.Id==uid,ct);
        if(!PremiumEntitlement.IsActive(user))return StatusCode(403,new{Message="PremiumRequired"});
        var track=await tracks.ActiveAsync(user.CurrentStageId,user.CurrentTrackId,ct);
        if(track is null)return NotFound();
        var allowed=await access.GetAllowedCategoryIdsAsync(User,ct)??new List<int>();
        // Continue with new, unattempted material; mistakes are handled by the
        // existing error notebook, not presented as new questions.
        var scopedProgress=TrackPractice.For(db,TrackPractice.Scope(HttpContext.RequestServices.GetRequiredService<IConfiguration>(),track.Id));
        var next=await tracks.ValidProblems(track.Id).Where(p=>allowed.Contains(p.CategoryId)&&
            !scopedProgress.Any(up=>up.UserId==uid&&up.ProblemId==p.Id&&(up.IsSolved||up.Attempts>0)))
            .OrderBy(p=>p.Category.Order).ThenBy(p=>p.Id)
            .Select(p=>new{p.Id,p.CategoryId,p.TitleAr,p.TitleEn}).FirstOrDefaultAsync(ct);
        var titles = await DutchContent.Titles(HttpContext, db, next == null ? Array.Empty<int>() : new[] { next.Id });
        return Ok(new{TrackId=track.Id,Problem=next == null ? null :
            new { next.Id,next.CategoryId,next.TitleAr,next.TitleEn,TitleNl=titles.GetValueOrDefault(next.Id) }});
    }

    [Authorize(Roles="Student")]
    [HttpGet("api/users/learning-tracks/{id:int}/progress")]
    public async Task<IActionResult> Progress(int id,CancellationToken ct)
    {
        if(!tracks.Enabled)return NotFound();
        var t=await tracks.VisibleTracks().SingleOrDefaultAsync(x=>x.Id==id,ct);
        if(t is null)return NotFound();
        var uid=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var allowed=await access.GetAllowedCategoryIdsAsync(User,ct)??new List<int>();
        var valid=tracks.ValidProblems(id);
        // A unique progress row per user/problem/scope makes this left join
        // equivalent to the separate inventory and progress aggregates.
        var scoped=TrackPractice.For(db,TrackPractice.Scope(HttpContext.RequestServices.GetRequiredService<IConfiguration>(),id))
            .AsNoTracking().Where(p=>p.UserId==uid);
        var rows=from problem in valid
            join p in scoped on problem.Id equals p.ProblemId into progressRows
            from progress in progressRows.DefaultIfEmpty()
            select new{problem.CategoryId,progress};
        var inventory=await rows.GroupBy(p=>p.CategoryId)
            .Select(g=>new{CategoryId=g.Key,Total=g.Count(),
                Solved=g.Count(p=>p.progress!=null&&p.progress.IsSolved),
                Attempted=g.Count(p=>p.progress!=null&&p.progress.Attempts>0),
                Mastered=g.Count(p=>p.progress!=null&&p.progress.MasteryStatus==MasteryStatuses.Mastered)}).ToListAsync(ct);
        var categories=inventory.Select(c=>new{c.CategoryId,ProblemsCount=c.Total,IsLocked=!allowed.Contains(c.CategoryId),
            c.Solved,c.Attempted,c.Mastered}).ToList();
        var total=inventory.Sum(c=>c.Total);var solved=categories.Sum(c=>c.Solved);
        return Ok(new{TrackId=id,t.StageId,TrackPracticeIsolationEnabled=TrackPractice.Enabled(HttpContext.RequestServices.GetRequiredService<IConfiguration>()),ProblemsCount=total,Solved=solved,CompletionPercent=total==0?0:Math.Round(100.0*solved/total,1),Categories=categories});
    }
}
