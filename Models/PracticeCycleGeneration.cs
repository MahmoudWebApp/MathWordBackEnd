namespace MathWorldAPI.Models;

// CategoryId=0 denotes the entire stage/track. Scope 0 retains legacy practice.
// Generations never expire; absence represents the initial cycle.
public sealed class PracticeCycleGeneration
{
    public int UserId { get; set; }
    public int StageId { get; set; }
    public int PracticeScopeId { get; set; }
    public int CategoryId { get; set; }
    public Guid Generation { get; set; }
}
