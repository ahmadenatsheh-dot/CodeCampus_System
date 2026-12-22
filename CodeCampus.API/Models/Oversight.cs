using CodeCampus.API.Roles;
using System.ComponentModel.DataAnnotations;

namespace CodeCampus.API.Models;

public sealed class AccountAction
{
    public long Id { get; set; }
    public int UserId { get; set; }
    public int? ActorId { get; set; }
    [MaxLength(255)] public string Actor { get; set; } = "";
    [MaxLength(16)] public string Action { get; set; } = "";
    [MaxLength(500)] public string Reason { get; set; } = "";
    public DateTime OccurredAt { get; set; }
    public DateTime? Until { get; set; }
}
public sealed class ExamEvent
{
    public long Id { get; set; }
    public int AttemptId { get; set; }
    public ExamAttempt Attempt { get; set; } = null!;
    public ViolationType Kind { get; set; }
    public DateTime OccurredAt { get; set; }
    public Guid? EventKey { get; set; }
}
