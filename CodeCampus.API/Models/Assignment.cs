using System.ComponentModel.DataAnnotations;
using CodeCampus.API.Models_Users;
using CodeCampus.API.Enums;

namespace CodeCampus.API.Models;

public class Assignment
{
    public int Id { get; set; }
    public int SectionId { get; set; }
    public Section Section { get; set; } = null!;
    [MaxLength(150)] public string Title { get; set; } = "";
    [MaxLength(5000)] public string Instructions { get; set; } = "";
    public DateTime DueAt { get; set; }
    public int Points { get; set; }
    public byte[]? Attachment { get; set; }
    [MaxLength(300)] public string? Expected { get; set; }
    public bool HoldGrades { get; set; }
    public ExamStatus Status { get; set; } = ExamStatus.Published;
    public DateTime? PublishAt { get; set; }
    public ICollection<HomeworkSubmission> Submissions { get; } = new List<HomeworkSubmission>();
}

public class HomeworkSubmission
{
        public int? OriginSection {get;set;}
    public int Id { get; set; }
    public int AssignmentId { get; set; }
    public Assignment Assignment { get; set; } = null!;
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    [MaxLength(8000)] public string Answer { get; set; } = "";
    public byte[]? Attachment { get; set; }
    public DateTime SubmittedAt { get; set; }
    public double? Score { get; set; }
}
